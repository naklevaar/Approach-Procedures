using System;
using System.Collections.Generic;
using ATS.Data;
using ATS.Presentation;
using UnityEngine;

namespace ATS.Runtime
{
    public class MCQQuizManager : MonoBehaviour
    {
        [Header("Quiz Data")]
        [SerializeField] private MCQQuizData quizData;

        [Header("UI Controller")]
        [SerializeField] private MCQUIController uiController;

        [Header("Settings")]
        [Tooltip("Automatically starts the quiz on Awake.")]
        [SerializeField] private bool autoStart = true;

        private struct AnswerRecord
        {
            public bool HasAnswered;    // true once at least one option is clicked
            public bool IsResolved;     // true once the correct answer is found
            public bool WasCorrect;     // true if correct on first attempt
            public bool[] TriedOptions; // tracks which options have been clicked
        }

        // ── State ─────────────────────────────────────────────────────

        private int _currentIndex;
        private int _correctCount;
        private int _answeredCount;
        private AnswerRecord[] _records;
        private bool _isShowingIntro;

        // ── Lifecycle ─────────────────────────────────────────────────

        private void Awake()
        { 
            uiController.OnOptionSelected += HandleOptionSelected;
            uiController.OnSolutionToggled += HandleSolutionToggled;
            uiController.OnNextClicked += HandleNext;
            uiController.OnPreviousClicked += HandlePrevious;
            Debug.Log("[MCQQuizManager] Successfully wired UI events.");
        }

        private void Start()
        {
            if (quizData == null)
            {
                Debug.LogError("[MCQQuizManager] quizData is NOT assigned! Please drag 'Quiz_AirspaceMCQ' into the 'Quiz Data' slot in the Inspector of MCQQuizManager.");
                return;
            }

            if (autoStart)
            {
                StartQuiz();
            }
        }

        private void OnDestroy()
        {
            if (uiController != null)
            {
                uiController.OnOptionSelected -= HandleOptionSelected;
                uiController.OnSolutionToggled -= HandleSolutionToggled;
                uiController.OnNextClicked -= HandleNext;
                uiController.OnPreviousClicked -= HandlePrevious;
            }
        }

        public void StartQuiz()
        {
            if (quizData == null || quizData.QuestionCount == 0)
            {
                Debug.LogWarning("[MCQQuizManager] Quiz data is null or has no questions.");
                return;
            }

            _currentIndex = 0;
            _correctCount = 0;
            _answeredCount = 0;
            _records = new AnswerRecord[quizData.QuestionCount];
            for (int i = 0; i < _records.Length; i++)
            {
                _records[i].TriedOptions = new bool[4];
            }

            // Header
            uiController.SetQuizHeader(quizData.QuizTitle);

            if (uiController.HasTitleBanner)
            {
                _isShowingIntro = true;
                _currentIndex = 0;
                uiController.ShowTitleBanner(quizData.QuestionCount);
            }
            else
            {
                _isShowingIntro = false;
                _currentIndex = 0;
                ShowCurrentQuestion();
            }
        }
        public (int correct, int total) GetScore() => (_correctCount, _answeredCount);

        // ── Event Handlers ────────────────────────────────────────────

        private void HandleOptionSelected(int optionIndex)
        {
            if (_isShowingIntro) return;

            // If already resolved (correct answer found), do not process further clicks
            if (_records[_currentIndex].IsResolved) return;

            // If this option was already tried, ignore
            if (_records[_currentIndex].TriedOptions != null && _records[_currentIndex].TriedOptions[optionIndex]) return;

            MCQQuestionData q = quizData.GetQuestion(_currentIndex);
            if (q == null) return;

            if (_records[_currentIndex].TriedOptions == null)
                _records[_currentIndex].TriedOptions = new bool[4];

            _records[_currentIndex].TriedOptions[optionIndex] = true;

            bool isCorrect = optionIndex == q.CorrectIndex;

            // Track first attempt for overall scoring
            if (!_records[_currentIndex].HasAnswered)
            {
                _records[_currentIndex].HasAnswered = true;
                _answeredCount++;
                if (isCorrect)
                {
                    _records[_currentIndex].WasCorrect = true;
                    _correctCount++;
                }
            }

            Debug.Log($"[MCQQuizManager] Processing click on option {optionIndex} (Correct is {q.CorrectIndex}). IsCorrect: {isCorrect}");

            // Apply feedback
            if (isCorrect)
            {
                _records[_currentIndex].IsResolved = true;
                uiController.ApplyCorrectAnswerFeedback(q.CorrectIndex);
                // Next button becomes interactable ONLY after correct answer!
                UpdateNavigation(true);
            }
            else
            {
                uiController.ApplyWrongAnswerFeedback(optionIndex);
                // On wrong answer, Next button remains disabled
                UpdateNavigation(false);
            }
        }

        private void HandleSolutionToggled()
        {
            // Handled directly inside MCQUIController on solution button click
        }

        private void HandleNext()
        {
            if (_isShowingIntro)
            {
                _isShowingIntro = false;
                _currentIndex = 0;
                uiController.HideTitleBanner(() => ShowCurrentQuestion());
                return;
            }

            // Only advance if resolved (correct answer chosen) and there is a next question
            if (!_records[_currentIndex].IsResolved) return;
            if (_currentIndex >= quizData.QuestionCount - 1)
            {
                UpdateNavigation(false);
                return;
            }

            _currentIndex++;
            ShowCurrentQuestion();
        }

        private void HandlePrevious()
        {
            if (_isShowingIntro) return;

            if (_currentIndex <= 0)
            {
                if (uiController.HasTitleBanner)
                {
                    _isShowingIntro = true;
                    uiController.ShowTitleBanner(quizData.QuestionCount);
                }
                return;
            }

            _currentIndex--;
            ShowCurrentQuestion();
        }

        // ── Helpers ───────────────────────────────────────────────────

        private void ShowCurrentQuestion()
        {
            MCQQuestionData q = quizData.GetQuestion(_currentIndex);
            if (q == null) return;

            bool alreadyAnswered = _records[_currentIndex].HasAnswered;

            if (alreadyAnswered)
            {
                // Review / attempted state — show resolved or partially tried state
                uiController.ShowAnsweredQuestion(
                    q,
                    _currentIndex,
                    quizData.QuestionCount,
                    _records[_currentIndex].TriedOptions,
                    _records[_currentIndex].IsResolved
                );
            }
            else
            {
                // Fresh question
                uiController.ShowQuestion(q, _currentIndex, quizData.QuestionCount);
            }

            // Next button is interactable ONLY if resolved (correct answer found) and not the last question
            bool canGoNext = _records[_currentIndex].IsResolved && _currentIndex < quizData.QuestionCount - 1;
            UpdateNavigation(canGoNext);
        }

        private void UpdateNavigation(bool canGoNext)
        {
            bool isLastQuestion = _currentIndex >= quizData.QuestionCount - 1;
            uiController.SetNavigation(_currentIndex, quizData.QuestionCount, canGoNext && !isLastQuestion);
        }
    }
}
