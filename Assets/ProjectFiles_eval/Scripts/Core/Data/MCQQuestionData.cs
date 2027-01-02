using UnityEngine;

namespace ATS.Data
{
    public enum CorrectOption
    {
        A = 0,
        B = 1,
        C = 2,
       //D = 3
    }

    /// <summary>
    /// Configuration asset for a single multiple-choice question.
    /// Create one asset per question via Create → ATS / MCQ Question Data.
    /// Fill in the question text, four options, the correct answer, and the explanation.
    /// </summary>
    [CreateAssetMenu(fileName = "MCQ_Q", menuName = "ATS/MCQ Question Data", order = 20)]
    public class MCQQuestionData : ScriptableObject
    {
        [Header("Section")]
        [Tooltip("Section header shown above the question, e.g. 'Section 1: Airspace Classes'.")]
        [SerializeField] private string sectionTitle;

        [Header("Question")]
        [TextArea(2, 5)]
        [SerializeField] private string questionText;

        [Header("Options")]
        [SerializeField] private string optionA;
        [SerializeField] private string optionB;
        [SerializeField] private string optionC;
        //[SerializeField] private string optionD;

        [Header("Answer")]
        [SerializeField] private CorrectOption correctAnswer;

        [Header("Explanation")]
        [TextArea(2, 6)]
        [SerializeField] private string explanation;

        // ── Public Accessors ──────────────────────────────────────────
        public string SectionTitle => sectionTitle;
        public string QuestionText => questionText;
        public string OptionA => optionA;
        public string OptionB => optionB;
        public string OptionC => optionC;
        //public string OptionD => optionD;
        public CorrectOption CorrectAnswer => correctAnswer;
        public string Explanation => explanation;

        /// <summary>
        /// Returns the option string for the given index (0=A, 1=B, 2=C, 3=D).
        /// </summary>
        public string GetOption(int index)
        {
            switch (index)
            {
                case 0: return optionA;
                case 1: return optionB;
                case 2: return optionC;
                //case 3: return optionD;
                default: return string.Empty;
            }
        }

        /// <summary>
        /// Returns the letter prefix for the given index (0→"A", 1→"B", etc.).
        /// </summary>
        public static string GetOptionLetter(int index)
        {
            switch (index)
            {
                case 0: return "A";
                case 1: return "B";
                case 2: return "C";
                //case 3: return "D";
                default: return "?";
            }
        }

        /// <summary>
        /// Returns the zero-based index of the correct answer.
        /// </summary>
        public int CorrectIndex => (int)correctAnswer;
    }
}
