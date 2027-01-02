using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class UIPanelButtonTextChanger : MonoBehaviour
{
    [Header("UI Panel")]
    [SerializeField] private GameObject panel;

    [Header("Panel Transform")]
    [SerializeField] private RectTransform panelRect;

    [Header("Text Inside Panel")]
    [SerializeField] private TMP_Text panelText;

    [Header("Buttons")]
    [SerializeField] private Button button1;
    [SerializeField] private Button button2;
    [SerializeField] private Button button3;
    [SerializeField] private Button button4;
    [SerializeField] private Button button5;

    [Header("Text For Each Button")]
    [TextArea(2, 5)]
    [SerializeField] private string button1Text;

    [TextArea(2, 5)]
    [SerializeField] private string button2Text;

    [TextArea(2, 5)]
    [SerializeField] private string button3Text;

    [TextArea(2, 5)]
    [SerializeField] private string button4Text;

    [TextArea(2, 5)]
    [SerializeField] private string button5Text;

    [Header("DOTween Settings")]
    [SerializeField] private float animationDuration = 0.4f;
    [SerializeField] private Ease openEase = Ease.OutBack;

    private Vector3 originalScale;

    // Category click tracking for TutorialFramework
    private readonly System.Collections.Generic.HashSet<int> visitedCategories = new System.Collections.Generic.HashSet<int>();

    public event System.Action<int> OnCategoryClicked;
    public event System.Action OnAllCategoriesClicked;

    public bool HasVisitedAllCategories => visitedCategories.Count >= 5;
    public int VisitedCategoryCount => visitedCategories.Count;
    public System.Collections.Generic.HashSet<int> VisitedCategories => visitedCategories;

    private void Awake()
    {
        if (panelRect != null)
        {
            originalScale = panelRect.localScale;
            if (originalScale == Vector3.zero)
            {
                originalScale = Vector3.one;
            }
        }

        if (panel != null)
        {
            panel.SetActive(false);
        }
    }

    private void Start()
    {
        if (button1 != null)
            button1.onClick.AddListener(() => HandleCategoryButtonClick(1, button1Text));

        if (button2 != null)
            button2.onClick.AddListener(() => HandleCategoryButtonClick(2, button2Text));

        if (button3 != null)
            button3.onClick.AddListener(() => HandleCategoryButtonClick(3, button3Text));

        if (button4 != null)
            button4.onClick.AddListener(() => HandleCategoryButtonClick(4, button4Text));

        if (button5 != null)
            button5.onClick.AddListener(() => HandleCategoryButtonClick(5, button5Text));
    }

    private void HandleCategoryButtonClick(int categoryIndex, string text)
    {
        ShowPanel(text);

        if (!visitedCategories.Contains(categoryIndex))
        {
            visitedCategories.Add(categoryIndex);
            OnCategoryClicked?.Invoke(categoryIndex);

            if (visitedCategories.Count >= 5)
            {
                OnAllCategoriesClicked?.Invoke();
            }
        }
    }

    public void ResetProgress()
    {
        visitedCategories.Clear();
    }

    private void ShowPanel(string newText)
    {
        // Change the panel text
        if (panelText != null)
        {
            panelText.text = newText;
        }

        if (panel == null || panelRect == null)
            return;

        // Stop any previous animation
        panelRect.DOKill();

        // Activate panel
        panel.SetActive(true);

        // Start from small scale
        panelRect.localScale = Vector3.zero;

        // DOTween open animation
        panelRect.DOScale(originalScale, animationDuration)
            .SetEase(openEase);
    }

    private void OnDestroy()
    {
        if (button1 != null)
            button1.onClick.RemoveAllListeners();

        if (button2 != null)
            button2.onClick.RemoveAllListeners();

        if (button3 != null)
            button3.onClick.RemoveAllListeners();

        if (button4 != null)
            button4.onClick.RemoveAllListeners();

        if (button5 != null)
            button5.onClick.RemoveAllListeners();

        if (panelRect != null)
            panelRect.DOKill();
    }
}