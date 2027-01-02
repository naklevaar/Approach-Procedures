using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MHCockpit.ModuleUI
{
    /// <summary>
    /// Navigation capsule middle: "Step 2 of 9" with dots, plus the Previous / Next buttons either side.
    /// In section mode (default), the dots represent the 6 course sections (Section 1 active),
    /// while the Previous and Next buttons navigate between the 9 steps of the active module.
    /// </summary>
    public class StepIndicator : MonoBehaviour
    {
        public ModuleUIRoot root;
        public TMP_Text label;
        public Button previousButton;
        public Button nextButton;
        [Tooltip("Hide Next on the last step (otherwise it is only dimmed).")]
        public bool hideNextOnLastStep = true;

        [Header("Dots")]
        [Tooltip("Row the dots are laid out in, centred.")]
        public RectTransform dotRow;
        [Tooltip("One dot per step or section, built into the scene (extra dots are hidden).")]
        public Image[] dots = new Image[0];
        public Sprite dotSprite;
        public float dotSize = 8f;
        public float currentWidth = 20f;
        public float gap = 6f;
        public Color doneColor = new Color(0.18f, 0.88f, 0.48f);
        public Color currentColor = new Color(0.945f, 0.761f, 0.012f); // #f1c203
        public Color restColor = new Color(0.231f, 0.224f, 0.235f, 0.85f); // #3b393c
        public Color mutedText = new Color(0.737f, 0.729f, 0.729f); // #bcbaba
        [Tooltip("Optional baked dot sprites per state (shown untinted); empty = dotSprite tinted with the colours above.")]
        public Sprite doneSprite, currentSprite, restSprite;

        [Header("Section Dots Mode")]
        [Tooltip("When enabled, the dots represent the 6 course sections while Previous/Next buttons control the module's 9 steps.")]
        public bool useSectionDots = true;
        public int totalSections = 6;
        public int currentSectionIndex = 0;

        IModuleNavigation Nav => root != null ? root.Navigation : null;

        void Start()
        {
            if (previousButton != null)
            {
                previousButton.onClick.AddListener(() =>
                {
                    if (Nav is IModuleSectionNavigation modNav) modNav.PreviousModule();
                    else Nav?.GoPrevious();
                });
            }
            if (nextButton != null)
            {
                nextButton.onClick.AddListener(() =>
                {
                    if (Nav is IModuleSectionNavigation modNav) modNav.NextModule();
                    else Nav?.GoNext();
                });
            }
            if (root != null) root.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (root != null) root.Changed -= Refresh;
        }

        public void Refresh()
        {
            var nav = Nav;
            if (nav == null) return;

            if (nav is IModuleSectionNavigation modNav)
            {
                int mods = modNav.ModuleCount, curMod = modNav.CurrentModuleIndex;
                if (label != null)
                    label.text = "<b>Module " + (curMod + 1) + "</b> <color=#" + ColorUtility.ToHtmlStringRGB(mutedText) + ">of " + mods + "</color>";
                if (previousButton != null) previousButton.interactable = modNav.CanGoPreviousModule;
                if (nextButton != null)
                {
                    nextButton.gameObject.SetActive(true);
                    nextButton.interactable = modNav.CanGoNextModule;
                }
                if (dots == null) return;

                int modCount = Mathf.Min(mods, dots.Length);
                int modActive = curMod;
                float gMod = gap;
                float rowW = dotRow != null ? dotRow.rect.width : 0f;
                if (rowW > 0f && modCount > 1)
                    gMod = Mathf.Max(1f, Mathf.Min(gap, (rowW - currentWidth - (modCount - 1) * dotSize) / (modCount - 1)));
                if (dotRow != null)
                {
                    var layout = dotRow.GetComponent<HorizontalLayoutGroup>();
                    if (layout != null) layout.spacing = gMod;
                }
                for (int i = 0; i < dots.Length; i++)
                {
                    var d = dots[i];
                    if (!d) continue;
                    bool on = i < modCount;
                    d.gameObject.SetActive(on);
                    if (!on) continue;
                    bool isCur = i == modActive, isDone = i < modActive;
                    d.sprite = isCur && currentSprite ? currentSprite : isDone && doneSprite ? doneSprite : restSprite ? restSprite : dotSprite;
                    d.color = d.sprite != dotSprite ? Color.white : (isCur ? currentColor : isDone ? doneColor : restColor);
                    var le = d.GetComponent<LayoutElement>();
                    if (le)
                    {
                        le.preferredWidth = isCur ? currentWidth : dotSize;
                        le.preferredHeight = dotSize;
                    }
                    else
                        d.rectTransform.sizeDelta = new Vector2(isCur ? currentWidth : dotSize, dotSize);
                }
                return;
            }

            int steps = nav.StepCount, current = nav.CurrentStep;
            if (label != null)
                label.text = "<b>Step " + (current + 1) + "</b> <color=#" + ColorUtility.ToHtmlStringRGB(mutedText) + ">of " + steps + "</color>";
            if (previousButton != null) previousButton.interactable = nav.CanGoPrevious;
            if (nextButton != null)
            {
                if (hideNextOnLastStep) nextButton.gameObject.SetActive(nav.HasNextStep);
                nextButton.interactable = nav.CanGoNext;
            }
            if (dots == null) return;

            // Determine dot count and active dot index based on mode
            int count = useSectionDots ? Mathf.Min(totalSections, dots.Length) : Mathf.Min(steps, dots.Length);
            int activeIndex = useSectionDots
                ? (steps > 0 && count > 0 ? Mathf.Clamp((current * count) / steps, 0, count - 1) : currentSectionIndex)
                : current;

            float g = gap;
            float rowWidth = dotRow != null ? dotRow.rect.width : 0f;
            if (rowWidth > 0f && count > 1)
                g = Mathf.Max(1f, Mathf.Min(gap, (rowWidth - currentWidth - (count - 1) * dotSize) / (count - 1)));
            float total = (count - 1) * (dotSize + g) + currentWidth;
            float x = -total * 0.5f;

            for (int i = 0; i < dots.Length; i++)
            {
                var d = dots[i];
                if (d == null) continue;
                bool visible = i < count;
                d.gameObject.SetActive(visible);
                if (!visible) continue;

                bool isCurrent = (i == activeIndex);
                float w = isCurrent ? currentWidth : dotSize;
                var r = d.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                r.pivot = new Vector2(0f, 0.5f);
                r.sizeDelta = new Vector2(w, dotSize);
                r.anchoredPosition = new Vector2(x, 0f);
                x += w + g;

                bool done = !isCurrent && (useSectionDots ? i < activeIndex : nav.IsStepCompleted(i));
                var baked = isCurrent ? currentSprite : done ? doneSprite : restSprite;
                if (baked != null)
                {
                    d.sprite = baked;
                    d.color = Color.white;
                }
                else d.color = isCurrent ? currentColor : done ? doneColor : restColor;
            }
        }
    }
}
