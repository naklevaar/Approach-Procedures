using System.Collections.Generic;
using UnityEngine;

namespace ATS.Data
{
    [CreateAssetMenu(fileName = "MCQQuiz_", menuName = "ATS/MCQ Quiz Data", order = 21)]
    public class MCQQuizData : ScriptableObject
    {
        [Header("Quiz Identity")]
        [SerializeField] private string quizTitle = "Airspace — MCQ";
        [SerializeField] private string quizSubtitle = "Air Law · Airspace Topic";

        [Header("Questions (Ordered)")]
        [SerializeField] private List<MCQQuestionData> questions = new List<MCQQuestionData>();

        public string QuizTitle => quizTitle;
        public string QuizSubtitle => quizSubtitle;
        public IReadOnlyList<MCQQuestionData> Questions => questions;
        public int QuestionCount => questions != null ? questions.Count : 0;

        public MCQQuestionData GetQuestion(int index)
        {
            if (questions != null && index >= 0 && index < questions.Count)
            {
                return questions[index];
            }
            return null;
        }

        public void SetQuestions(List<MCQQuestionData> newQuestions)
        {
            questions = newQuestions;
        }
    }
}
