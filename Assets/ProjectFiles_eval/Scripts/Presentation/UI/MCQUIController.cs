using System;
using System.Collections;
using System.Collections.Generic;
using ATS.Data;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ATS.Presentation
{
    public class MCQUIController : MonoBehaviour
    {
        [Header("Header")]
        [SerializeField] private TMP_Text quizTitleText;

        [Header("Question Card")]
        public CanvasGroup questionCardGroup;
        [SerializeField] private TMP_Text questionText;

        [Header("Option Buttons (A, B, C, D — in order)")]
        [SerializeField] private Button[] optionButtons;

        [Tooltip("Images of the 4 option buttons. If left empty, auto-detected from optionButtons.")]
        [SerializeField] private Image[] optionImages;

        [Header("Option Sprites")]
        [SerializeField] private Sprite optionDefaultSprite;
        [SerializeField] private Sprite optionCorrectSprite;
        [SerializeField] private Sprite optionWrongSprite;

        [Header("Solution Button & Sprites")]
        [SerializeField] private Button solutionButton;
        [SerializeField] private Image solutionButtonImage;
        [SerializeField] private Sprite solutionDefaultSprite;
        [SerializeField] private Sprite solutionCorrectSprite;
        [SerializeField] private Sprite solutionWrongSprite;

        [Header("Solution Panel")]
        [Tooltip("The Solution Panel GameObject. Can be assigned directly or via solutionPanelGroup.")]
        [SerializeField] private GameObject solutionPanel;
        [SerializeField] private CanvasGroup solutionPanelGroup;
        [SerializeField] private RectTransform solutionPanelRect;

        [Tooltip("Optional close button inside the solution panel.")]
        [SerializeField] private Button solutionPanelCloseButton;

        [SerializeField] private TMP_Text explanationText;

        [Header("Title / Intro Banner")]
        [Tooltip("The Title_Banner panel GameObject in Canvas_SSO. If left empty, auto-detected.")]
        [SerializeField] private GameObject titleBanner;

        [Tooltip("CanvasGroup on the Title_Banner panel for fading in and out. If left empty, auto-detected.")]
        [SerializeField] private CanvasGroup titleBannerCanvasGroup;

        [SerializeField] private float titleBannerFadeDuration = 0.4f;

        [Header("Post Processing / Depth of Field")]
        [Tooltip("The Global Volume in the scene.")]
        [SerializeField] private Volume globalVolume;

        [Tooltip("If true, Depth of Field Bokeh is disabled during Title_Banner, and restored with existing profile values when evaluation starts.")]
        [SerializeField] private bool manageDepthOfField = true;

        [Header("Navigation")]
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text navIndicatorText;

        [Header("Animation Timings")]
        [SerializeField] private float cardFadeDuration = 0.3f;
        [SerializeField] private float solutionSlideDuration = 0.4f;
        [SerializeField] private float optionPunchScale = 0.08f;

        public AudioSource audioSource;
        public AudioClip correctAns;
        public AudioClip wrongAns;

        public event Action<int> OnOptionSelected;
        public event Action OnSolutionToggled;
        public event Action OnNextClicked;
        public event Action OnPreviousClicked;

        private bool _isTitleBannerActive;
        private bool _solutionVisible;
        private int _lastSolutionToggleFrame = -1;

        private Tween _bannerTween;
        private Tween _cardTween;
        private Tween _solutionTween;

        private float _solutionPanelOpenY;
        private float _solutionPanelClosedY;

        private Image[] _optionImages;
        private TMP_Text[] _optionLabels;
        private Vector3[] _optionInitialScales;

        public bool HasTitleBanner =>
            titleBanner != null || titleBannerCanvasGroup != null;

        public bool IsTitleBannerActive =>
            _isTitleBannerActive;


        // ================================================================
        // AWAKE
        // ================================================================

        private void Awake()
        {
            // IMPORTANT:
            // There are 4 options: A, B, C, D.
            _optionImages = new Image[4];
            _optionLabels = new TMP_Text[4];
            _optionInitialScales = new Vector3[4];

            // Check for EventSystem in scene
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                Debug.LogError(
                    "[MCQUIController] CRITICAL: No EventSystem found in the scene! " +
                    "Without an EventSystem, buttons cannot be clicked."
                );
            }

            // ------------------------------------------------------------
            // OPTION BUTTONS
            // ------------------------------------------------------------

            if (optionButtons != null)
            {
                for (int i = 0; i < optionButtons.Length && i < 4; i++)
                {
                    if (optionButtons[i] != null)
                    {
                        Image img =
                            (optionImages != null &&
                             i < optionImages.Length &&
                             optionImages[i] != null)
                            ? optionImages[i]
                            : (optionButtons[i].image != null
                                ? optionButtons[i].image
                                : optionButtons[i].GetComponentInChildren<Image>());

                        _optionImages[i] = img;

                        _optionLabels[i] =
                            optionButtons[i].GetComponentInChildren<TMP_Text>();

                        _optionInitialScales[i] =
                            optionButtons[i].transform.localScale;

                        // Ensure disabled color doesn't tint custom sprites
                        if (optionButtons[i].transition ==
                            Selectable.Transition.ColorTint)
                        {
                            var colors = optionButtons[i].colors;
                            colors.disabledColor = Color.white;
                            optionButtons[i].colors = colors;
                        }
                    }
                    else
                    {
                        Debug.LogWarning(
                            $"[MCQUIController] optionButtons[{i}] is NOT assigned."
                        );
                    }
                }

                // Add button listeners
                for (int i = 0; i < optionButtons.Length && i < 4; i++)
                {
                    if (optionButtons[i] == null)
                        continue;

                    int captured = i;

                    Debug.Log("Captured Btn : " + i);

                    optionButtons[i].onClick.AddListener(() =>
                    {
                        Debug.Log(
                            $"[MCQUIController] Option {captured} button clicked!"
                        );

                        OnOptionSelected?.Invoke(captured);
                    });
                }
            }


            // ============================================================
            // SOLUTION BUTTON
            // ============================================================

            if (solutionButton != null)
            {
                solutionButton.onClick.AddListener(() =>
                {
                    Debug.Log(
                        $"[MCQUIController] >>> SOLUTION BUTTON CLICKED via Button.onClick! " +
                        $"Frame: {Time.frameCount}, Button: {solutionButton.name} <<<"
                    );

                    ToggleSolutionPanel();
                    OnSolutionToggled?.Invoke();
                });

                var trigger =
                    solutionButton.gameObject.GetComponent<EventTrigger>()
                    ?? solutionButton.gameObject.AddComponent<EventTrigger>();

                var entry =
                    new EventTrigger.Entry
                    {
                        eventID = EventTriggerType.PointerClick
                    };

                entry.callback.AddListener((data) =>
                {
                    Debug.Log(
                        $"[MCQUIController] >>> SOLUTION BUTTON CLICKED via EventTrigger! " +
                        $"Frame: {Time.frameCount}, Button: {solutionButton.name} <<<"
                    );

                    ToggleSolutionPanel();
                    OnSolutionToggled?.Invoke();
                });

                trigger.triggers.Add(entry);


                // Prevent transparent parent containers from blocking clicks
                if (optionButtons != null &&
                    optionButtons.Length > 0 &&
                    optionButtons[0] != null)
                {
                    Transform p = optionButtons[0].transform.parent;

                    while (p != null && p != transform)
                    {
                        Image cImg = p.GetComponent<Image>();

                        if (cImg != null &&
                            (cImg.color.a < 0.05f || cImg.sprite == null))
                        {
                            Debug.Log(
                                $"[MCQUIController] Disabled raycastTarget on transparent " +
                                $"container '{p.name}' to prevent blocking solutionButton clicks."
                            );

                            cImg.raycastTarget = false;
                        }

                        p = p.parent;
                    }
                }

                solutionButton.transform.SetAsLastSibling();

                Debug.Log(
                    $"[MCQUIController] solutionButton initialized: " +
                    $"{solutionButton.name} (hasImage: {solutionButtonImage != null}). " +
                    $"Setting initial state to inactive..."
                );

                SetSolutionButtonActive(false);
            }
            else
            {
                Debug.LogError(
                    "[MCQUIController] CRITICAL: solutionButton is NOT assigned!"
                );
            }


            // ============================================================
            // PREVIOUS BUTTON
            // ============================================================

            if (prevButton != null)
            {
                prevButton.onClick.AddListener(
                    () => OnPreviousClicked?.Invoke()
                );
            }
            else
            {
                Debug.LogWarning(
                    "[MCQUIController] prevButton is NOT assigned!"
                );
            }


            // ============================================================
            // NEXT BUTTON
            // ============================================================

            if (nextButton != null)
            {
                nextButton.interactable = false;

                nextButton.onClick.AddListener(
                    () => OnNextClicked?.Invoke()
                );
            }
            else
            {
                Debug.LogWarning(
                    "[MCQUIController] nextButton is NOT assigned!"
                );
            }


            // ============================================================
            // SOLUTION PANEL AUTO-DETECTION
            // ============================================================

            if (solutionPanelGroup == null &&
                solutionPanel != null)
            {
                solutionPanelGroup =
                    solutionPanel.GetComponent<CanvasGroup>()
                    ?? solutionPanel.AddComponent<CanvasGroup>();
            }

            if (solutionPanel == null &&
                solutionPanelGroup != null)
            {
                solutionPanel =
                    solutionPanelGroup.gameObject;
            }

            if (solutionPanelRect == null)
            {
                if (solutionPanelGroup != null)
                {
                    solutionPanelRect =
                        solutionPanelGroup.GetComponent<RectTransform>();
                }
                else if (solutionPanel != null)
                {
                    solutionPanelRect =
                        solutionPanel.GetComponent<RectTransform>();
                }
            }

            if (solutionPanelRect != null)
            {
                _solutionPanelOpenY =
                    solutionPanelRect.anchoredPosition.y;

                _solutionPanelClosedY =
                    _solutionPanelOpenY - 40f;
            }


            // ============================================================
            // SOLUTION CLOSE BUTTON
            // ============================================================

            if (solutionPanelCloseButton != null)
            {
                solutionPanelCloseButton.onClick.AddListener(() =>
                {
                    Debug.Log(
                        "[MCQUIController] Solution panel close button clicked!"
                    );

                    HideSolutionPanel(false);
                });
            }


            // ============================================================
            // INITIAL SOLUTION PANEL STATE
            // ============================================================

            if (solutionPanelGroup != null)
            {
                solutionPanelGroup.alpha = 0f;
                solutionPanelGroup.interactable = false;
                solutionPanelGroup.blocksRaycasts = false;
                solutionPanelGroup.gameObject.SetActive(false);
            }


            // ============================================================
            // QUESTION CARD INITIAL STATE
            // ============================================================

            if (questionCardGroup != null)
            {
                questionCardGroup.interactable = true;
                questionCardGroup.blocksRaycasts = true;
            }


            // ============================================================
            // TITLE BANNER AUTO-DETECTION
            // ============================================================

            if (titleBanner == null &&
                titleBannerCanvasGroup == null)
            {
                foreach (var cg in
                         transform.root.GetComponentsInChildren<CanvasGroup>(true))
                {
                    string n = cg.gameObject.name.ToLower();

                    if (n.Contains("title_banner") ||
                        n.Contains("titlebanner") ||
                        n == "title_banner")
                    {
                        titleBanner = cg.gameObject;
                        titleBannerCanvasGroup = cg;

                        Debug.Log(
                            $"[MCQUIController] Auto-detected titleBanner: {cg.gameObject.name}"
                        );

                        break;
                    }
                }
            }


            if (titleBanner != null &&
                titleBannerCanvasGroup == null)
            {
                titleBannerCanvasGroup =
                    titleBanner.GetComponent<CanvasGroup>()
                    ?? titleBanner.AddComponent<CanvasGroup>();
            }
        }


        // ================================================================
        // PUBLIC METHODS
        // ================================================================

        public void SelectOption(int optionIndex)
        {
            Debug.Log(
                $"[MCQUIController] SelectOption called with index: {optionIndex}"
            );

            OnOptionSelected?.Invoke(optionIndex);
        }


        public void SetQuizHeader(string title)
        {
            if (quizTitleText != null)
                quizTitleText.text = title;
        }


        public void SetNavigation(
            int currentIndex,
            int totalCount,
            bool canGoNext)
        {
            if (_isTitleBannerActive)
                return;

            string currentStr =
                (currentIndex + 1).ToString("D2");

            string totalStr =
                totalCount.ToString("D2");

            if (navIndicatorText != null)
                navIndicatorText.text =
                    $"{currentStr} / {totalStr}";

            if (prevButton != null)
                prevButton.interactable =
                    currentIndex > 0 || HasTitleBanner;

            bool canProceed =
                canGoNext &&
                currentIndex < totalCount - 1;

            if (nextButton != null)
                nextButton.interactable = canProceed;
        }


        // ================================================================
        // TITLE BANNER
        // ================================================================

        public void ShowTitleBanner(
            int totalQuestions,
            Action onComplete = null)
        {
            _isTitleBannerActive = true;

            Debug.Log(
                "[MCQUIController] ShowTitleBanner called. Fading in title banner..."
            );

            SetDepthOfFieldState(false);

            SetSolutionButtonActive(false);
            HideSolutionPanel(true);

            if (navIndicatorText != null)
            {
                navIndicatorText.gameObject.SetActive(true);
                navIndicatorText.text =
                    $"01 / {totalQuestions:D2}";
            }

            if (prevButton != null)
                prevButton.interactable = false;

            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(true);
                nextButton.interactable = true;
            }


            // ------------------------------------------------------------
            // Make question card hidden while intro is active
            // ------------------------------------------------------------

            if (questionCardGroup != null)
            {
                _cardTween?.Kill();

                questionCardGroup.alpha = 0f;
                questionCardGroup.interactable = false;
                questionCardGroup.blocksRaycasts = false;
            }


            // ------------------------------------------------------------
            // Fade in Title Banner
            // ------------------------------------------------------------

            if (titleBanner != null)
                titleBanner.SetActive(true);

            if (titleBannerCanvasGroup != null)
            {
                titleBannerCanvasGroup.interactable = true;
                titleBannerCanvasGroup.blocksRaycasts = true;

                _bannerTween?.Kill();

                _bannerTween =
                    titleBannerCanvasGroup
                        .DOFade(1f, titleBannerFadeDuration)
                        .SetEase(Ease.OutCubic)
                        .SetLink(gameObject)
                        .OnComplete(() =>
                        {
                            onComplete?.Invoke();
                        });
            }
            else
            {
                onComplete?.Invoke();
            }
        }


        public void HideTitleBanner(Action onComplete = null)
        {
            _isTitleBannerActive = false;

            Debug.Log(
                "[MCQUIController] HideTitleBanner called. Fading out title banner..."
            );

            if (nextButton != null)
                nextButton.interactable = false;


            if (titleBannerCanvasGroup != null)
            {
                titleBannerCanvasGroup.interactable = false;
                titleBannerCanvasGroup.blocksRaycasts = false;

                _bannerTween?.Kill();

                _bannerTween =
                    titleBannerCanvasGroup
                        .DOFade(0f, titleBannerFadeDuration)
                        .SetEase(Ease.InCubic)
                        .SetLink(gameObject)
                        .OnComplete(() =>
                        {
                            if (titleBanner != null)
                                titleBanner.SetActive(false);

                            SetDepthOfFieldState(true);

                            // IMPORTANT:
                            // Cancel any previous question fade.
                            _cardTween?.Kill();

                            // Keep question card hidden until
                            // ShowQuestion() prepares it.
                            if (questionCardGroup != null)
                            {
                                questionCardGroup.alpha = 0f;
                                questionCardGroup.interactable = false;
                                questionCardGroup.blocksRaycasts = false;
                                questionCardGroup.gameObject.SetActive(true);
                            }

                            onComplete?.Invoke();
                        });
            }
            else
            {
                if (titleBanner != null)
                    titleBanner.SetActive(false);

                SetDepthOfFieldState(true);

                _cardTween?.Kill();

                if (questionCardGroup != null)
                {
                    questionCardGroup.alpha = 0f;
                    questionCardGroup.interactable = false;
                    questionCardGroup.blocksRaycasts = false;
                    questionCardGroup.gameObject.SetActive(true);
                }

                onComplete?.Invoke();
            }
        }


        // ================================================================
        // DEPTH OF FIELD
        // ================================================================

        public void SetDepthOfFieldState(bool evaluationActive)
        {
            if (!manageDepthOfField ||
                globalVolume == null)
                return;

            try
            {
                if (globalVolume.profile != null &&
                    globalVolume.profile.TryGet(
                        out DepthOfField dof))
                {
                    if (evaluationActive)
                    {
                        dof.active = true;
                        dof.mode.Override(
                            DepthOfFieldMode.Bokeh
                        );

                        Debug.Log(
                            "[MCQUIController] Evaluation started -> " +
                            "Depth of Field activated with Bokeh profile values."
                        );
                    }
                    else
                    {
                        dof.active = false;

                        Debug.Log(
                            "[MCQUIController] Title_Banner active -> " +
                            "Depth of Field deactivated."
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                    $"[MCQUIController] Error setting Depth of Field state: {ex.Message}"
                );
            }
        }


        // ================================================================
        // OPTION SPRITES
        // ================================================================

        private void SetOptionSprite(
            int index,
            Sprite sprite)
        {
            if (index < 0 ||
                index >= 4 ||
                sprite == null)
                return;

            Image img =
                (optionImages != null &&
                 index < optionImages.Length &&
                 optionImages[index] != null)
                ? optionImages[index]
                : (_optionImages != null &&
                   index < _optionImages.Length
                    ? _optionImages[index]
                    : null);

            if (img != null)
            {
                img.sprite = sprite;
                img.overrideSprite = sprite;
                img.color = Color.white;
            }
        }


        private void SetSolutionSprite(Sprite sprite)
        {
            if (sprite == null)
                return;

            Image img =
                solutionButtonImage != null
                ? solutionButtonImage
                : solutionButton?.image;

            if (img != null)
            {
                img.sprite = sprite;
                img.overrideSprite = sprite;
                img.color = Color.white;
            }
        }


        // ================================================================
        // SHOW NEW QUESTION
        // ================================================================

        public void ShowQuestion(
            MCQQuestionData data,
            int questionIndex,
            int totalQuestions,
            Action onComplete = null)
        {
            if (questionCardGroup == null)
            {
                Debug.LogWarning(
                    "[MCQUIController] questionCardGroup is NULL!"
                );

                return;
            }

            // ------------------------------------------------------------
            // IMPORTANT FIX
            // ------------------------------------------------------------

            // Stop previous card animation completely.
            _cardTween?.Kill();

            // Make sure the GameObject is active.
            questionCardGroup.gameObject.SetActive(true);

            // Start directly at alpha 0.
            // We do NOT use FadeCard(0) here.
            questionCardGroup.alpha = 0f;

            questionCardGroup.interactable = false;
            questionCardGroup.blocksRaycasts = false;


            // ------------------------------------------------------------
            // Reset solution state
            // ------------------------------------------------------------

            SetSolutionButtonActive(false);

            if (nextButton != null)
                nextButton.interactable = false;

            HideSolutionPanel(true);


            // ------------------------------------------------------------
            // Question text
            // ------------------------------------------------------------

            if (questionText != null)
            {
                string qNum =
                    (questionIndex + 1).ToString("D2");

                questionText.text =
                    $"{qNum}. {data.QuestionText}";
            }


            // ------------------------------------------------------------
            // Options
            // ------------------------------------------------------------

            for (int i = 0; i < 4; i++)
            {
                if (optionButtons != null &&
                    i < optionButtons.Length &&
                    optionButtons[i] != null)
                {
                    optionButtons[i].interactable = true;
                    optionButtons[i].transform.localScale =
                        _optionInitialScales[i];
                }

                if (optionDefaultSprite != null)
                    SetOptionSprite(i, optionDefaultSprite);

                if (_optionLabels != null &&
                    i < _optionLabels.Length &&
                    _optionLabels[i] != null)
                {
                    _optionLabels[i].text =
                        data.GetOption(i);
                }
            }


            // ------------------------------------------------------------
            // Solution button
            // ------------------------------------------------------------

            SetSolutionButtonActive(false);

            if (solutionDefaultSprite != null)
                SetSolutionSprite(solutionDefaultSprite);

            HideSolutionPanel(true);

            if (explanationText != null)
                explanationText.text =
                    data.Explanation;


            // ------------------------------------------------------------
            // Fade ONLY from 0 -> 1
            // ------------------------------------------------------------

            _cardTween =
                questionCardGroup
                    .DOFade(1f, cardFadeDuration)
                    .SetEase(Ease.OutCubic)
                    .SetLink(gameObject)
                    .OnStart(() =>
                    {
                        Debug.Log(
                            "[MCQUIController] ShowQuestion -> Card fade started: 0 -> 1"
                        );
                    })
                    .OnComplete(() =>
                    {
                        questionCardGroup.alpha = 1f;
                        questionCardGroup.interactable = true;
                        questionCardGroup.blocksRaycasts = true;

                        Debug.Log(
                            "[MCQUIController] ShowQuestion -> Card fade completed. Alpha = " +
                            questionCardGroup.alpha
                        );

                        onComplete?.Invoke();
                    });
        }


        // ================================================================
        // SHOW ANSWERED QUESTION
        // ================================================================

        public void ShowAnsweredQuestion(
            MCQQuestionData data,
            int questionIndex,
            int totalQuestions,
            bool[] triedOptions,
            bool isResolved)
        {
            if (questionCardGroup == null)
            {
                Debug.LogWarning(
                    "[MCQUIController] questionCardGroup is NULL!"
                );

                return;
            }

            // ------------------------------------------------------------
            // IMPORTANT FIX
            // ------------------------------------------------------------

            // Stop any previous question-card animation.
            _cardTween?.Kill();

            // Make sure card is active.
            questionCardGroup.gameObject.SetActive(true);

            // Start directly from alpha 0.
            questionCardGroup.alpha = 0f;

            questionCardGroup.interactable = false;
            questionCardGroup.blocksRaycasts = false;


            // ------------------------------------------------------------
            // Question text
            // ------------------------------------------------------------

            if (questionText != null)
            {
                string qNum =
                    (questionIndex + 1).ToString("D2");

                questionText.text =
                    $"{qNum}. {data.QuestionText}";
            }


            bool hasAnyAttempted = false;


            // ------------------------------------------------------------
            // Options
            // ------------------------------------------------------------

            for (int i = 0; i < 4; i++)
            {
                bool hasTried =
                    triedOptions != null &&
                    i < triedOptions.Length &&
                    triedOptions[i];

                if (hasTried)
                    hasAnyAttempted = true;

                bool isCorrect =
                    i == data.CorrectIndex;


                if (optionButtons != null &&
                    i < optionButtons.Length &&
                    optionButtons[i] != null)
                {
                    optionButtons[i].interactable =
                        !isResolved && !hasTried;

                    optionButtons[i].transform.localScale =
                        _optionInitialScales[i];
                }


                if (isCorrect &&
                    isResolved &&
                    optionCorrectSprite != null)
                {
                    SetOptionSprite(
                        i,
                        optionCorrectSprite
                    );
                }
                else if (hasTried &&
                         optionWrongSprite != null)
                {
                    SetOptionSprite(
                        i,
                        optionWrongSprite
                    );
                }
                else if (optionDefaultSprite != null)
                {
                    SetOptionSprite(
                        i,
                        optionDefaultSprite
                    );
                }


                if (_optionLabels != null &&
                    i < _optionLabels.Length &&
                    _optionLabels[i] != null)
                {
                    _optionLabels[i].text =
                        data.GetOption(i);
                }
            }


            // ------------------------------------------------------------
            // Solution
            // ------------------------------------------------------------

            bool canViewSolution =
                hasAnyAttempted || isResolved;

            SetSolutionButtonActive(
                canViewSolution
            );


            if (isResolved &&
                solutionCorrectSprite != null)
            {
                SetSolutionSprite(
                    solutionCorrectSprite
                );
            }
            else if (solutionWrongSprite != null)
            {
                SetSolutionSprite(
                    solutionWrongSprite
                );
            }


            HideSolutionPanel(true);


            if (explanationText != null)
                explanationText.text =
                    data.Explanation;


            // ------------------------------------------------------------
            // Fade ONLY from 0 -> 1
            // ------------------------------------------------------------

            _cardTween =
                questionCardGroup
                    .DOFade(1f, cardFadeDuration)
                    .SetEase(Ease.OutCubic)
                    .SetLink(gameObject)
                    .OnStart(() =>
                    {
                        Debug.Log(
                            "[MCQUIController] ShowAnsweredQuestion -> " +
                            "Card fade started: 0 -> 1"
                        );
                    })
                    .OnComplete(() =>
                    {
                        questionCardGroup.alpha = 1f;
                        questionCardGroup.interactable = true;
                        questionCardGroup.blocksRaycasts = true;

                        Debug.Log(
                            "[MCQUIController] ShowAnsweredQuestion -> " +
                            "Card fade completed. Alpha = " +
                            questionCardGroup.alpha
                        );
                    });
        }


        // ================================================================
        // WRONG ANSWER
        // ================================================================

        public void ApplyWrongAnswerFeedback(
            int selectedIndex)
        {
            if (optionWrongSprite != null)
            {
                SetOptionSprite(
                    selectedIndex,
                    optionWrongSprite
                );
            }

            if (optionButtons != null &&
                selectedIndex >= 0 &&
                selectedIndex < optionButtons.Length &&
                optionButtons[selectedIndex] != null)
            {
                optionButtons[selectedIndex]
                    .transform
                    .DOPunchScale(
                        Vector3.one * optionPunchScale,
                        0.4f,
                        6,
                        0.7f
                    );

                optionButtons[selectedIndex]
                    .interactable = false;
            }

            if (solutionWrongSprite != null)
            {
                SetSolutionSprite(
                    solutionWrongSprite
                );
            }

            if (audioSource != null &&
                wrongAns != null)
            {
                audioSource.PlayOneShot(wrongAns);
            }

            SetSolutionButtonActive(true);
        }


        // ================================================================
        // CORRECT ANSWER
        // ================================================================

        public void ApplyCorrectAnswerFeedback(
            int correctIndex)
        {
            if (optionButtons != null)
            {
                for (int i = 0; i < optionButtons.Length && i < 4; i++)
                {
                    if (optionButtons[i] != null)
                        optionButtons[i].interactable = false;
                }
            }


            if (optionCorrectSprite != null)
            {
                SetOptionSprite(
                    correctIndex,
                    optionCorrectSprite
                );
            }


            if (optionButtons != null &&
                correctIndex >= 0 &&
                correctIndex < optionButtons.Length &&
                optionButtons[correctIndex] != null)
            {
                optionButtons[correctIndex]
                    .transform
                    .DOPunchScale(
                        Vector3.one * optionPunchScale,
                        0.5f,
                        8,
                        0.5f
                    );
            }


            if (solutionCorrectSprite != null)
            {
                SetSolutionSprite(
                    solutionCorrectSprite
                );
            }


            if (audioSource != null &&
                correctAns != null)
            {
                audioSource.PlayOneShot(
                    correctAns
                );
            }

            SetSolutionButtonActive(true);
        }


        // ================================================================
        // SOLUTION BUTTON
        // ================================================================

        public void SetSolutionButtonActive(
            bool active)
        {
            Debug.Log(
                $"[MCQUIController] SetSolutionButtonActive({active}) called. " +
                $"solutionButton is: " +
                $"{(solutionButton != null ? solutionButton.name : "NULL")}"
            );

            if (solutionButton != null)
            {
                solutionButton.gameObject.SetActive(active);
                solutionButton.interactable = active;

                CanvasGroup cg =
                    solutionButton.GetComponent<CanvasGroup>();

                if (cg != null)
                {
                    cg.alpha = active ? 1f : 0f;
                    cg.interactable = active;
                    cg.blocksRaycasts = active;
                }

                if (active)
                    solutionButton.transform.SetAsLastSibling();
            }
        }


        public void OnSolutionButtonClicked()
        {
            Debug.Log(
                $"[MCQUIController] >>> OnSolutionButtonClicked() " +
                $"called directly from Inspector/UI! Frame: {Time.frameCount} <<<"
            );

            ToggleSolutionPanel();
            OnSolutionToggled?.Invoke();
        }


        public void OnSolutionClicked() =>
            OnSolutionButtonClicked();


        public void ApplyAnswerFeedback(
            int selectedIndex,
            int correctIndex)
        {
            if (selectedIndex == correctIndex)
                ApplyCorrectAnswerFeedback(
                    correctIndex
                );
            else
                ApplyWrongAnswerFeedback(
                    selectedIndex
                );
        }


        // ================================================================
        // SOLUTION PANEL
        // ================================================================

        public void ToggleSolutionPanel()
        {
            Debug.Log(
                $"[MCQUIController] ToggleSolutionPanel called! " +
                $"Current _solutionVisible={_solutionVisible}, " +
                $"frame={Time.frameCount}, " +
                $"lastToggleFrame={_lastSolutionToggleFrame}"
            );

            if (Time.frameCount ==
                _lastSolutionToggleFrame)
            {
                Debug.Log(
                    "[MCQUIController] ToggleSolutionPanel: " +
                    "duplicate call in same frame suppressed."
                );

                return;
            }

            _lastSolutionToggleFrame =
                Time.frameCount;


            if (_solutionVisible)
            {
                HideSolutionPanel(false);
            }
            else
            {
                ShowSolutionPanel();
            }
        }


        public void OpenSolutionPanel() =>
            ShowSolutionPanel();


        public void CloseSolutionPanel() =>
            HideSolutionPanel(false);


        public void ShowSolutionPanel()
        {
            Debug.Log(
                $"[MCQUIController] ShowSolutionPanel starting... " +
                $"solutionPanelGroup is " +
                $"{(solutionPanelGroup != null ? solutionPanelGroup.name : "NULL")}, " +
                $"solutionPanel is " +
                $"{(solutionPanel != null ? solutionPanel.name : "NULL")}"
            );

            if (solutionPanelGroup == null &&
                solutionPanel != null)
            {
                solutionPanelGroup =
                    solutionPanel.GetComponent<CanvasGroup>()
                    ?? solutionPanel.AddComponent<CanvasGroup>();
            }

            if (solutionPanelGroup == null)
            {
                Debug.LogError(
                    "[MCQUIController] ShowSolutionPanel FAILED: " +
                    "solutionPanelGroup is null!"
                );

                return;
            }

            _solutionVisible = true;

            _solutionTween?.Kill();

            solutionPanelGroup.gameObject.SetActive(true);

            solutionPanelGroup.alpha = 1f;
            solutionPanelGroup.interactable = true;
            solutionPanelGroup.blocksRaycasts = true;

            solutionPanelGroup.transform.SetAsLastSibling();

            if (solutionPanel != null)
                solutionPanel.transform.SetAsLastSibling();


            if (solutionPanelRect != null)
            {
                solutionPanelRect.DOKill();

                solutionPanelRect.anchoredPosition =
                    new Vector2(
                        solutionPanelRect.anchoredPosition.x,
                        _solutionPanelClosedY
                    );

                solutionPanelRect
                    .DOAnchorPosY(
                        _solutionPanelOpenY,
                        solutionSlideDuration
                    )
                    .SetEase(Ease.OutBack);
            }


            _solutionTween =
                solutionPanelGroup
                    .DOFade(
                        1f,
                        solutionSlideDuration
                    )
                    .SetEase(Ease.OutCubic);


            UpdateSolutionButtonLabel(true);
        }


        public void HideSolutionPanel(
            bool immediate)
        {
            Debug.Log(
                $"[MCQUIController] HideSolutionPanel(immediate={immediate}) starting..."
            );

            if (solutionPanelGroup == null &&
                solutionPanel != null)
            {
                solutionPanelGroup =
                    solutionPanel.GetComponent<CanvasGroup>();
            }

            if (solutionPanelGroup == null)
                return;


            _solutionVisible = false;

            _solutionTween?.Kill();

            solutionPanelGroup.interactable = false;
            solutionPanelGroup.blocksRaycasts = false;


            if (immediate)
            {
                solutionPanelGroup.alpha = 0f;

                solutionPanelGroup.gameObject.SetActive(false);

                if (solutionPanelRect != null)
                {
                    solutionPanelRect.DOKill();

                    solutionPanelRect.anchoredPosition =
                        new Vector2(
                            solutionPanelRect.anchoredPosition.x,
                            _solutionPanelOpenY
                        );
                }
            }
            else
            {
                if (solutionPanelRect != null)
                {
                    solutionPanelRect.DOKill();

                    solutionPanelRect
                        .DOAnchorPosY(
                            _solutionPanelClosedY,
                            solutionSlideDuration * 0.8f
                        )
                        .SetEase(Ease.InBack);
                }


                _solutionTween =
                    solutionPanelGroup
                        .DOFade(
                            0f,
                            solutionSlideDuration * 0.8f
                        )
                        .SetEase(Ease.InCubic)
                        .OnComplete(() =>
                        {
                            solutionPanelGroup
                                .gameObject
                                .SetActive(false);
                        });
            }


            UpdateSolutionButtonLabel(false);
        }


        private void UpdateSolutionButtonLabel(
            bool isOpen)
        {
            if (solutionButton == null)
                return;

            TMP_Text label =
                solutionButton
                    .GetComponentInChildren<TMP_Text>();

            if (label != null)
            {
                label.text =
                    isOpen
                    ? "Hide Explanation"
                    : "View Explanation";
            }
        }


        // ================================================================
        // UPDATE
        // ================================================================

        private void Update()
        {
            Vector2 mousePos = Vector2.zero;
            bool clicked = false;

            if (UnityEngine.InputSystem.Mouse.current != null &&
                UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
            {
                mousePos =
                    UnityEngine.InputSystem.Mouse.current
                        .position
                        .ReadValue();

                clicked = true;
            }


            if (clicked &&
                solutionButton != null &&
                solutionButton.gameObject.activeInHierarchy)
            {
                RectTransform rect =
                    solutionButton
                        .GetComponent<RectTransform>();

                if (rect != null)
                {
                    Canvas canvas =
                        GetComponentInParent<Canvas>();

                    Camera cam =
                        (canvas != null &&
                         canvas.renderMode !=
                         RenderMode.ScreenSpaceOverlay)
                        ? canvas.worldCamera
                        : null;


                    if (RectTransformUtility
                        .RectangleContainsScreenPoint(
                            rect,
                            mousePos,
                            cam))
                    {
                        Debug.Log(
                            $"[MCQUIController] >>> SCREEN BOUNDS CLICK " +
                            $"on solutionButton detected at {mousePos}! " +
                            $"Frame: {Time.frameCount} <<<"
                        );

                        ToggleSolutionPanel();
                        OnSolutionToggled?.Invoke();
                    }
                }
            }
        }


        // ================================================================
        // FADE CARD
        // ================================================================

        private void FadeCard(
            float targetAlpha,
            float duration,
            Action onComplete = null)
        {
            if (questionCardGroup == null)
            {
                onComplete?.Invoke();
                return;
            }

            _cardTween?.Kill();

            _cardTween =
                questionCardGroup
                    .DOFade(
                        targetAlpha,
                        duration
                    )
                    .SetEase(
                        targetAlpha > 0.5f
                        ? Ease.OutCubic
                        : Ease.InCubic
                    )
                    .SetLink(gameObject)
                    .OnComplete(() =>
                    {
                        onComplete?.Invoke();
                    });
        }


        // ================================================================
        // DESTROY
        // ================================================================

        private void OnDestroy()
        {
            _bannerTween?.Kill();
            _cardTween?.Kill();
            _solutionTween?.Kill();
        }
    }
}