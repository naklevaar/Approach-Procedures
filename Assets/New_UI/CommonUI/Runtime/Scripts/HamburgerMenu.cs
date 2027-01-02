using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace MHCockpit.ModuleUI
{
    /// <summary>
    /// Menu drawer behind the hamburger: slides in from the left over an 85 % dark veil and pauses the simulation;
    /// ✕, a tap on the veil, Esc / Back or the hamburger again slide it back out and resume.
    /// Contents: progress ("N of M completed"), collapsible section accordion containing the 9 steps
    /// (completed = green tick badge, current = blue rounded active frame),
    /// Sound switch, Skip Step, Restart Topic, Restart Module, Guide and Exit.
    /// </summary>
    public class HamburgerMenu : MonoBehaviour
    {
        [Serializable]
        public class EntryRow
        {
            public Button button;
            public Image background;
            public Image numberBackground;
            public TMP_Text number;
            public Image tick;
            public TMP_Text label;
            public GameObject tag;
            public Image tagBackground;
            public TMP_Text tagText;
        }

        public ModuleUIRoot root;
        public Button openButton;
        public Button closeButton;
        [Tooltip("Disabled while the drawer is open so the two pauses don't fight.")]
        public Button pauseButton;

        [Header("Veil and drawer")]
        public CanvasGroup overlay;
        public Button closeCatcher;
        public CanvasGroup drawer;
        public RectTransform drawerRect;
        public float drawerWidth = 520f;
        public float slideTime = 0.3f;

        [Header("Progress")]
        public TMP_Text progressText;
        [Tooltip("One segment per entry, built into the scene; extra segments are hidden and the rest share the row width.")]
        public Image[] progressSegments = new Image[0];
        public float progressRowWidth = 226f;
        public float progressGap = 4.5f;

        [Header("Entry list / Accordion")]
        public Button levelsToggle;
        public RectTransform levelsChevron;
        public CanvasGroup levelsList;
        [Tooltip("Content of the list's scroll view; its height follows the number of entries.")]
        public RectTransform listContent;
        public float rowPitch = 48f;
        [Tooltip("Everything below the list; slides up by the list height when the list is collapsed.")]
        public RectTransform belowLevels;
        public float levelsListHeight = 432f;
        [Tooltip("Rows built into the scene; rows beyond the module's entry count are hidden.")]
        public EntryRow[] rows = new EntryRow[0];

        [Header("Section Card Header (Module 01)")]
        public Image sectionCheckBadge;
        public TMP_Text sectionTitleText;
        public TMP_Text sectionRefText;
        public TMP_Text sectionProgressText;

        [Header("Replicated Sprites")]
        public Sprite tickSprite;            // Assets/UI/Icon_Step_Tick.png
        public Sprite activeFrameSprite;     // Assets/UI/Frame_Step_Active.png
        public Sprite moduleCheckSprite;     // Assets/UI/Icon_Module_Check.png

        [Header("Drawer Items")]
        public Button homeButton;
        public Button soundButton;
        public Image soundTrack;
        public RectTransform soundKnob;
        public TMP_Text soundState;
        public Button skipButton;
        public Button restartTopicButton;
        public Button restartModuleButton;
        public Button guideButton;
        public Button exitButton;

        [Header("Guide")]
        public GuideTour guide;

        [Header("Settings")]
        public string mutePrefKey = "ModuleUI.Muted";
        public Color namedColor = new Color(0.18f, 0.88f, 0.48f);
        public Color currentColor = new Color(0.231f, 0.224f, 0.235f); // #3b393c
        public Color cyan = new Color(0.945f, 0.761f, 0.012f);         // #f1c203
        public Color rowColor = new Color(0f, 0f, 0f, 0f);
        public Color restColor = new Color(0.231f, 0.224f, 0.235f, 0.85f);
        public Color switchOff = new Color(0.231f, 0.224f, 0.235f, 0.85f);
        public Color currentNumberText = new Color(0f, 0f, 0f);
        public Color numberText = new Color(0.737f, 0.729f, 0.729f); // #bcbaba

        static HamburgerMenu active;
        bool open;
        bool levelsExpanded = true;
        float t;
        float savedTimeScale = 1f;
        bool savedAudioPause;
        Vector2 belowRest;
        float progressLeft = float.NaN;

        IModuleNavigation Nav => root != null ? root.Navigation : null;

        void Awake()
        {
            active = this;

#if UNITY_EDITOR
            if (tickSprite == null) tickSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Icon_Step_Tick.png");
            if (activeFrameSprite == null) activeFrameSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Frame_Step_Active.png");
            if (moduleCheckSprite == null) moduleCheckSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Icon_Module_Check.png");
#endif

            if (openButton != null) openButton.onClick.AddListener(Toggle);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (closeCatcher != null) closeCatcher.onClick.AddListener(Close);
            if (soundButton != null) soundButton.onClick.AddListener(ToggleSound);
            if (skipButton != null) skipButton.onClick.AddListener(SkipStep);
            if (restartTopicButton != null) restartTopicButton.onClick.AddListener(RestartTopic);
            if (restartModuleButton != null) restartModuleButton.onClick.AddListener(RestartModule);
            if (exitButton != null) exitButton.onClick.AddListener(Exit);
            if (guideButton != null) guideButton.onClick.AddListener(StartGuide);
            if (levelsToggle != null) levelsToggle.onClick.AddListener(ToggleLevels);

            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null || rows[i].button == null) continue;
                int entry = i;
                rows[i].button.onClick.AddListener(() => SelectEntry(entry));
            }

            if (belowLevels != null) belowRest = belowLevels.anchoredPosition;
            if (progressSegments.Length > 0 && progressSegments[0] != null) progressLeft = progressSegments[0].rectTransform.anchoredPosition.x;

            if (listContent == null && rows != null && rows.Length > 0 && rows[0] != null && rows[0].button != null)
            {
                listContent = rows[0].button.transform.parent as RectTransform;
            }
            EnsureLevelsListScrollable();

            ApplySound(PlayerPrefs.GetInt(mutePrefKey, 0) == 0);
            SetVisible(false);
        }

        void EnsureLevelsListScrollable()
        {
            if (levelsList == null || listContent == null) return;

            RectTransform listRect = levelsList.GetComponent<RectTransform>();
            ScrollRect sr = levelsList.GetComponent<ScrollRect>();
            if (sr == null) sr = levelsList.GetComponentInParent<ScrollRect>();
            if (sr == null) sr = levelsList.gameObject.AddComponent<ScrollRect>();

            sr.vertical = true;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.inertia = true;
            sr.decelerationRate = 0.135f;
            sr.scrollSensitivity = 35f;
            sr.content = listContent;
            if (sr.viewport == null && listRect != null)
            {
                sr.viewport = listRect;
            }

            if (listRect != null && listRect.GetComponent<Mask>() == null && listRect.GetComponent<RectMask2D>() == null)
            {
                listRect.gameObject.AddComponent<RectMask2D>();
            }
            levelsList.blocksRaycasts = true;
        }

        void EnsureRowCount(int targetCount)
        {
            if (targetCount <= 0 || rows == null || rows.Length == 0) return;

            EntryRow template = null;
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] != null && rows[i].button != null)
                {
                    template = rows[i];
                    break;
                }
            }
            if (template == null) return;

            Transform parent = listContent != null ? (Transform)listContent : template.button.transform.parent;
            if (parent == null) return;

            Transform tplRoot = template.button.transform;
            string bgPath = GetRelativePath(tplRoot, template.background != null ? template.background.transform : null);
            string numBgPath = GetRelativePath(tplRoot, template.numberBackground != null ? template.numberBackground.transform : null);
            string numPath = GetRelativePath(tplRoot, template.number != null ? template.number.transform : null);
            string tickPath = GetRelativePath(tplRoot, template.tick != null ? template.tick.transform : null);
            string labelPath = GetRelativePath(tplRoot, template.label != null ? template.label.transform : null);
            string tagPath = GetRelativePath(tplRoot, template.tag != null ? template.tag.transform : null);
            string tagBgPath = GetRelativePath(tplRoot, template.tagBackground != null ? template.tagBackground.transform : null);
            string tagTextPath = GetRelativePath(tplRoot, template.tagText != null ? template.tagText.transform : null);

            if (rows.Length < targetCount)
            {
                Array.Resize(ref rows, targetCount);
            }

            for (int i = 0; i < targetCount; i++)
            {
                if (rows[i] != null && rows[i].button != null) continue;

                GameObject cloneGo = Instantiate(tplRoot.gameObject, parent, false);
                cloneGo.name = $"Row_{i + 1:00}";
                Transform cloneRoot = cloneGo.transform;
                cloneRoot.SetSiblingIndex(Mathf.Min(i, parent.childCount - 1));

                var newRow = new EntryRow
                {
                    button = cloneGo.GetComponent<Button>(),
                    background = FindComponentByRelativePath<Image>(cloneRoot, bgPath),
                    numberBackground = FindComponentByRelativePath<Image>(cloneRoot, numBgPath),
                    number = FindComponentByRelativePath<TMP_Text>(cloneRoot, numPath),
                    tick = FindComponentByRelativePath<Image>(cloneRoot, tickPath),
                    label = FindComponentByRelativePath<TMP_Text>(cloneRoot, labelPath),
                    tag = FindGameObjectByRelativePath(cloneRoot, tagPath),
                    tagBackground = FindComponentByRelativePath<Image>(cloneRoot, tagBgPath),
                    tagText = FindComponentByRelativePath<TMP_Text>(cloneRoot, tagTextPath)
                };

                if (newRow.button != null)
                {
                    newRow.button.onClick.RemoveAllListeners();
                    int entry = i;
                    newRow.button.onClick.AddListener(() => SelectEntry(entry));
                }

                rows[i] = newRow;
            }
        }

        static string GetRelativePath(Transform rootTf, Transform targetTf)
        {
            if (rootTf == null || targetTf == null) return null;
            if (targetTf == rootTf) return string.Empty;

            var parts = new System.Collections.Generic.List<string>();
            Transform cur = targetTf;
            while (cur != null && cur != rootTf)
            {
                parts.Add(cur.name);
                cur = cur.parent;
            }
            if (cur != rootTf) return null;
            parts.Reverse();
            return string.Join("/", parts);
        }

        static Transform FindTransformByRelativePath(Transform rootTf, string relPath)
        {
            if (rootTf == null || relPath == null) return null;
            return relPath.Length == 0 ? rootTf : rootTf.Find(relPath);
        }

        static T FindComponentByRelativePath<T>(Transform rootTf, string relPath) where T : Component
        {
            Transform t = FindTransformByRelativePath(rootTf, relPath);
            return t != null ? t.GetComponent<T>() : null;
        }

        static GameObject FindGameObjectByRelativePath(Transform rootTf, string relPath)
        {
            Transform t = FindTransformByRelativePath(rootTf, relPath);
            return t != null ? t.gameObject : null;
        }

        void Start()
        {
            if (root != null) root.Changed += Refresh;
        }

        void OnDestroy()
        {
            if (root != null) root.Changed -= Refresh;
            if (open) RestorePause();
            if (active == this) active = null;
        }

        public static bool IsOpen => active != null && active.open;
        public bool isOpen => open;

        public static void CloseActive()
        {
            if (active != null) active.Close();
        }

        public void Toggle()
        {
            if (open) Close();
            else Open();
        }

        public void Open()
        {
            if (open) return;
            savedTimeScale = Time.timeScale;
            savedAudioPause = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (pauseButton != null) pauseButton.interactable = false;
            open = true;
            Refresh();
            SetVisible(true);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            RestorePause();
            if (overlay != null) overlay.blocksRaycasts = false;
            if (drawer != null) drawer.blocksRaycasts = false;
        }

        public void SetOpen(bool value)
        {
            if (value) Open();
            else Close();
        }

        void RestorePause()
        {
            Time.timeScale = savedTimeScale;
            AudioListener.pause = savedAudioPause;
            if (pauseButton != null) pauseButton.interactable = true;
        }

        void Update()
        {
            float target = open ? 1f : 0f;
            if (Mathf.Approximately(t, target)) return;
            t = Mathf.MoveTowards(t, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, slideTime));
            Apply();
            if (!open && t <= 0f) SetVisible(false);
        }

        void Apply()
        {
            float e = 1f - Mathf.Pow(1f - t, 3f);
            if (overlay != null) overlay.alpha = e;
            if (drawerRect != null) drawerRect.anchoredPosition = new Vector2(Mathf.Lerp(-drawerWidth - 30f, 0f, e), drawerRect.anchoredPosition.y);
        }

        void SetVisible(bool visible)
        {
            if (overlay != null)
            {
                overlay.gameObject.SetActive(visible);
                overlay.blocksRaycasts = visible;
                if (visible) overlay.transform.SetAsLastSibling();
            }
            if (drawer != null)
            {
                drawer.gameObject.SetActive(visible);
                drawer.blocksRaycasts = visible;
                if (visible) drawer.transform.SetAsLastSibling();
            }
            if (visible && guide != null && GuideTour.IsActive) guide.BringToFront();
            if (!visible) t = 0f;
            Apply();
        }

        // ---------- State ----------

        public void Refresh()
        {
            var nav = Nav;
            if (nav == null) return;
            EnsureRowCount(nav.EntryCount);
            int count = Mathf.Min(nav.EntryCount, rows.Length);

            int completed = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                if (row == null) continue;
                bool visible = i < count;
                if (row.button != null) row.button.gameObject.SetActive(visible);
                if (!visible) continue;

                bool done = nav.IsEntryCompleted(i);
                bool current = nav.IsEntryCurrent(i); // Active step frame shows even when completed
                if (done) completed++;

                // 1. Tick icon image
                if (row.tick != null)
                {
                    if (tickSprite != null)
                    {
                        row.tick.sprite = tickSprite;
                        row.tick.color = Color.white;
                    }
                    row.tick.gameObject.SetActive(done);
                }

                // Numbers: hide when graphic tick icon is used
                if (row.number != null)
                {
                    row.number.gameObject.SetActive(!done);
                    if (!done)
                    {
                        row.number.text = (i + 1).ToString();
                        row.number.color = current ? currentNumberText : numberText;
                    }
                }

                if (row.numberBackground != null)
                {
                    row.numberBackground.gameObject.SetActive(done || current);
                    if (done && tickSprite != null)
                    {
                        UILook.SetColor(row.numberBackground, Color.clear);
                    }
                    else
                    {
                        UILook.SetColor(row.numberBackground, done ? namedColor : current ? cyan : Color.clear);
                    }
                }

                // 2. Active outline frame on row background
                if (row.background != null)
                {
                    if (current)
                    {
                        row.background.gameObject.SetActive(true);
                        if (activeFrameSprite != null)
                        {
                            row.background.sprite = activeFrameSprite;
                            row.background.type = Image.Type.Sliced;
                            row.background.color = Color.white;
                        }
                        else
                        {
                            UILook.SetColor(row.background, currentColor);
                        }
                    }
                    else
                    {
                        if (activeFrameSprite != null)
                        {
                            row.background.gameObject.SetActive(false);
                        }
                        else
                        {
                            UILook.SetColor(row.background, rowColor);
                        }
                    }
                }

                // 3. Label
                if (row.label != null)
                {
                    row.label.text = nav.EntryName(i);
                    row.label.fontStyle = current ? FontStyles.Bold : FontStyles.Normal;
                    row.label.color = current ? Color.black : new Color(0.737f, 0.729f, 0.729f);
                }

                // Hide old text tag
                if (row.tag != null)
                {
                    row.tag.SetActive(false);
                }
            }

            if (listContent != null)
            {
                if (listContent.GetComponent<ContentSizeFitter>() == null)
                {
                    listContent.sizeDelta = new Vector2(listContent.sizeDelta.x, count * rowPitch);
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(listContent);
            }
            EnsureLevelsListScrollable();

            if (progressText != null)
                progressText.text = "<b>" + completed + "</b> of " + count + " completed";

            // Section Card Header values
            if (sectionTitleText != null) sectionTitleText.text = "1. Dividing the Sky";
            if (sectionRefText != null) sectionRefText.text = "§14.1 – 14.5";
            if (sectionProgressText != null) sectionProgressText.text = $"{completed}/{count}";
            if (sectionCheckBadge != null)
            {
                if (moduleCheckSprite != null) sectionCheckBadge.sprite = moduleCheckSprite;
                sectionCheckBadge.gameObject.SetActive(completed >= count);
            }

            // Progress segments
            int segs = Mathf.Min(count, progressSegments.Length);
            float w = segs > 0 ? (progressRowWidth - progressGap * (segs - 1)) / segs : 0f;
            float left = float.IsNaN(progressLeft) ? 0f : progressLeft;
            for (int i = 0; i < progressSegments.Length; i++)
            {
                var seg = progressSegments[i];
                if (seg == null) continue;
                seg.gameObject.SetActive(i < segs);
                if (i >= segs) continue;
                var r = seg.rectTransform;
                r.sizeDelta = new Vector2(w, r.sizeDelta.y);
                r.anchoredPosition = new Vector2(left + i * (w + progressGap), r.anchoredPosition.y);
                bool done = nav.IsEntryCompleted(i);
                UILook.SetColor(seg, done ? namedColor : nav.IsEntryCurrent(i) ? cyan : restColor);
            }
        }

        void ToggleLevels()
        {
            //levelsExpanded = !levelsExpanded;
            //if (levelsList != null)
            //{
            //    levelsList.DOKill();
            //    levelsList.blocksRaycasts = levelsExpanded;
            //    levelsList.interactable = levelsExpanded;
            //    levelsList.DOFade(levelsExpanded ? 1f : 0f, 0.25f).SetUpdate(true);
            //}
            //if (levelsChevron != null)
            //{
            //    levelsChevron.DOKill();
            //    levelsChevron.DORotate(new Vector3(0f, 0f, levelsExpanded ? 0f : -90f), 0.25f).SetUpdate(true);
            //}
            //if (belowLevels != null)
            //{
            //    belowLevels.DOKill();
            //    Vector2 targetPos = belowRest + new Vector2(0f, levelsExpanded ? 0f : levelsListHeight);
            //    belowLevels.DOAnchorPos(targetPos, 0.25f).SetUpdate(true);
            //}
        }

        // ---------- Items ----------

        void SelectEntry(int entry)
        {
            Nav?.SelectEntry(entry);
            Close();
        }

        void ToggleSound()
        {
            bool on = AudioListener.volume <= 0f;
            ApplySound(on);
            PlayerPrefs.SetInt(mutePrefKey, on ? 0 : 1);
            PlayerPrefs.Save();
        }

        void ApplySound(bool on)
        {
            AudioListener.volume = on ? 1f : 0f;
            UILook.SetColor(soundTrack, on ? cyan : switchOff);
            if (soundKnob != null) soundKnob.anchoredPosition = new Vector2(on ? 14f : -14f, 0f);
            if (soundState != null) soundState.text = on ? "On" : "Off";
        }

        void StartGuide()
        {
            Close();
            if (guide == null) guide = FindFirstObjectByType<GuideTour>(FindObjectsInactive.Include);
            if (guide != null)
            {
                guide.gameObject.SetActive(true);
                guide.StartTour();
            }
        }

        void SkipStep()
        {
            Nav?.SkipStep();
            Close();
        }

        void RestartTopic()
        {
            Nav?.RestartStep();
            Close();
        }

        void RestartModule()
        {
            Nav?.RestartModule();
            Close();
        }

        void Exit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
