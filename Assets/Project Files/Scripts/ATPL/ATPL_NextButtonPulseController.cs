using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MHCockpit.ModuleUI;

namespace ATPL.Core
{
    public enum NextButtonHighlightMode
    {
        [Tooltip("Highlights after buttons or sliders on the slide are interacted with.")]
        AfterInteractionsOnly = 0,

        [Tooltip("Highlights continuously as soon as the slide starts (always on).")]
        Continuous = 1
    }

    /// <summary>
    /// Highlights the Navigation Capsule Next button (Btn_Next) with an unmistakable,
    /// glowing cyan spotlight pulse ring matching the UI Guide Tour's spotlight pulse effect
    /// once the user has interacted with the slide controls (or continuously if configured).
    /// Resets automatically whenever transitioning to a new slide.
    /// </summary>
    public class ATPL_NextButtonPulseController : MonoBehaviour
    {
        public static ATPL_NextButtonPulseController Instance { get; private set; }

        [System.Serializable]
        public class PulseButtonEntry
        {
            public Button button;
            public RectTransform buttonRect;
            public RectTransform parentRect;
            public GameObject containerObj;
            public RectTransform containerRect;

            // Dual-ring spotlight visuals matching GuideTour
            public RectTransform staticRingRect;
            public Image staticRingImage;
            public RectTransform pulseWave1Rect;
            public Image pulseWave1Image;
            public RectTransform pulseWave2Rect;
            public Image pulseWave2Image;

            // Optional button inner highlight
            public Graphic buttonHighlightGraphic;
        }

        [Header("Highlight Trigger Mechanism")]
        [Tooltip("Choose when the Next button highlight triggers:\n- AfterInteractionsOnly: Highlights after buttons or sliders are interacted with.\n- Continuous: Highlights continuously at all times.")]
        [SerializeField] private NextButtonHighlightMode highlightMode = NextButtonHighlightMode.AfterInteractionsOnly;

        public NextButtonHighlightMode HighlightMode
        {
            get => highlightMode;
            set
            {
                highlightMode = value;
                UpdatePulseState();
            }
        }

        private void OnValidate()
        {
            if (Application.isPlaying && pulseEntries != null && pulseEntries.Count > 0 && pulseEntries[0].containerObj != null)
            {
                UpdatePulseState();
            }
        }

        [Header("Target Buttons")]
        [SerializeField] private Button nextButton;
        [SerializeField] private List<PulseButtonEntry> pulseEntries = new List<PulseButtonEntry>();

        [Header("GuideTour Spotlight Sprite")]
        [SerializeField] private Sprite spotlightRingSprite;

        [Header("Slide Completion Overlay Position")]
        [Tooltip("Exact target overlay position for Next Button slides completion highlight")]
        [SerializeField] private Vector3 slideCompletionOverlayPosition = new Vector3(502f, -41f, 0f);

        [Header("Visual Tuning")]
        [SerializeField] private Color pulseColor = new Color(0.12f, 0.78f, 0.95f, 1f); // Cockpit Cyan
        [SerializeField] private float pulseFrequency = 0.85f;
        [SerializeField] private float maxGrowPixels = 26f;

        [Header("Runtime State")]
        [SerializeField] private bool hasInteractedWithSlide = false;
        [SerializeField] private bool isPulsing = false;
        [SerializeField] private int currentActiveSlideIndex = -1;

        private static Sprite cachedFallbackRingSprite;

        public bool HasInteractedWithSlide => hasInteractedWithSlide;
        public bool IsPulsing => isPulsing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance == null && FindFirstObjectByType<ATPL_NextButtonPulseController>() == null)
            {
                var systems = GameObject.Find("ATPL_Systems");
                if (systems != null)
                {
                    systems.AddComponent<ATPL_NextButtonPulseController>();
                }
                else
                {
                    var go = new GameObject("ATPL_NextButtonPulseController");
                    go.AddComponent<ATPL_NextButtonPulseController>();
                }
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResolveSpotlightSprite();
        }

        private void Start()
        {
            FindAllNextButtons();
            SetupPulseOverlays();

            if (ATPL_MasterController.Instance != null)
            {
                ATPL_MasterController.Instance.OnSceneChanged += OnSlideChanged;
                ATPL_MasterController.Instance.OnSlideRequirementStateChanged += OnRequirementStateChanged;
            }

           // GuideTour.OnTourEnded += OnTourEnded;
            UIButtonFeedback.Clicked += HandleGlobalButtonClicked;

            OnSlideChanged();
        }

        private void OnDestroy()
        {
            if (ATPL_MasterController.Instance != null)
            {
                ATPL_MasterController.Instance.OnSceneChanged -= OnSlideChanged;
                ATPL_MasterController.Instance.OnSlideRequirementStateChanged -= OnRequirementStateChanged;
            }
            //GuideTour.OnTourEnded -= OnTourEnded;
            UIButtonFeedback.Clicked -= HandleGlobalButtonClicked;

            // Cleanup created overlays
            for (int i = 0; i < pulseEntries.Count; i++)
            {
                if (pulseEntries[i] != null && pulseEntries[i].containerObj != null)
                {
                    Destroy(pulseEntries[i].containerObj);
                }
            }

            if (Instance == this) Instance = null;
        }

        private void ResolveSpotlightSprite()
        {
            // 1. First priority: Grab the exact ringRound sprite serialized on GuideTour inside Canvas Screen Space
            var canvasScreenSpace = GameObject.Find("Canvas Screen Space");
            var tour = canvasScreenSpace != null
                ? canvasScreenSpace.GetComponentInChildren<GuideTour>(true)
                : null;
            if (tour == null) tour = FindFirstObjectByType<GuideTour>();
            if (tour != null && tour.ringRound != null)
            {
                spotlightRingSprite = tour.ringRound;
                return;
            }

#if UNITY_EDITOR
            // 2. Editor AssetDatabase fallback
            if (spotlightRingSprite == null)
            {
                spotlightRingSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/New_UI/CommonUI/Runtime/Sprites/Guide/Spotlight_Ring_Round.png");
                if (spotlightRingSprite != null) return;
            }
#endif

            // 3. Procedural high-visibility fallback sprite
            if (spotlightRingSprite == null)
            {
                if (cachedFallbackRingSprite == null)
                {
                    cachedFallbackRingSprite = CreateProceduralRingSprite(128);
                }
                spotlightRingSprite = cachedFallbackRingSprite;
            }
        }

        public void FindAllNextButtons()
        {
            List<Button> foundButtons = new List<Button>();

            // 1. Primary Navigation Capsule Next button (StepIndicator inside Canvas Screen Space first)
            var canvasScreenSpace = GameObject.Find("Canvas Screen Space");
            var stepInd = canvasScreenSpace != null
                ? canvasScreenSpace.GetComponentInChildren<StepIndicator>(true)
                : null;
            if (stepInd == null) stepInd = FindFirstObjectByType<StepIndicator>();
            if (stepInd != null && stepInd.nextButton != null)
            {
                if (!foundButtons.Contains(stepInd.nextButton))
                    foundButtons.Add(stepInd.nextButton);
            }

            // 2. Direct search for NavCapsule/Btn_Next inside Canvas Screen Space first
            Transform navCapsuleTf = null;
            if (canvasScreenSpace != null)
            {
                foreach (var t in canvasScreenSpace.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "NavCapsule")
                    {
                        navCapsuleTf = t;
                        break;
                    }
                }
            }
            if (navCapsuleTf == null)
            {
                var navCapsule = GameObject.Find("NavCapsule");
                if (navCapsule != null) navCapsuleTf = navCapsule.transform;
            }
            if (navCapsuleTf != null)
            {
                var btnNextInCapsule = navCapsuleTf.Find("Btn_Next");
                if (btnNextInCapsule != null)
                {
                    var btn = btnNextInCapsule.GetComponent<Button>();
                    if (btn != null && !foundButtons.Contains(btn))
                        foundButtons.Add(btn);
                }
            }

            // 3. Right Drawer Sticky Navigation Next button
            var stickyNextObj = GameObject.Find("BtnNext");
            if (stickyNextObj != null)
            {
                var btn = stickyNextObj.GetComponent<Button>();
                if (btn != null && !foundButtons.Contains(btn))
                    foundButtons.Add(btn);
            }

            // 4. Fallback search for any other Btn_Next not in GuideTour
            if (foundButtons.Count == 0)
            {
                var allNextBtns = FindObjectsByType<Button>(FindObjectsSortMode.None);
                foreach (var b in allNextBtns)
                {
                    if (b != null && (b.name == "Btn_Next" || b.name == "BtnNext"))
                    {
                        if (b.transform.parent != null && b.transform.parent.name == "Actions") continue;
                        if (!foundButtons.Contains(b))
                            foundButtons.Add(b);
                    }
                }
            }

            // Rebuild entries list
            pulseEntries.Clear();
            foreach (var b in foundButtons)
            {
                if (b == null) continue;
                var rt = b.GetComponent<RectTransform>();
                var pRt = b.transform.parent as RectTransform;

                Graphic hlGraphic = null;
                var hl = b.transform.Find("Highlight");
                if (hl != null) hlGraphic = hl.GetComponent<Graphic>();

                pulseEntries.Add(new PulseButtonEntry
                {
                    button = b,
                    buttonRect = rt,
                    parentRect = pRt,
                    buttonHighlightGraphic = hlGraphic
                });
            }

            if (pulseEntries.Count > 0)
            {
                nextButton = pulseEntries[0].button;
            }
        }

        public void SetupPulseOverlays()
        {
            if (pulseEntries.Count == 0) FindAllNextButtons();
            if (spotlightRingSprite == null) ResolveSpotlightSprite();

            for (int i = 0; i < pulseEntries.Count; i++)
            {
                var entry = pulseEntries[i];
                if (entry == null || entry.button == null || entry.buttonRect == null) continue;

                Transform parentTransform = entry.parentRect != null ? (Transform)entry.parentRect : entry.buttonRect;
                string overlayName = entry.button.name + "_PulseHighlighterOverlay";

                Transform existing = parentTransform.Find(overlayName);
                if (existing != null)
                {
                    entry.containerObj = existing.gameObject;
                    entry.containerRect = entry.containerObj.GetComponent<RectTransform>();
                    if (entry.containerRect != null)
                    {
                        entry.containerRect.anchorMin = new Vector2(0f, 1f);
                        entry.containerRect.anchorMax = new Vector2(0f, 1f);
                        entry.containerRect.pivot = new Vector2(0.5f, 0.5f);
                        entry.containerRect.localPosition = slideCompletionOverlayPosition;
                        entry.containerRect.anchoredPosition = new Vector2(slideCompletionOverlayPosition.x, slideCompletionOverlayPosition.y);
                    }
                    BindOverlayComponents(entry);
                }
                else
                {
                    entry.containerObj = new GameObject(overlayName);
                    entry.containerRect = entry.containerObj.AddComponent<RectTransform>();
                    entry.containerRect.SetParent(parentTransform, false);
                    entry.containerRect.anchorMin = new Vector2(0f, 1f);
                    entry.containerRect.anchorMax = new Vector2(0f, 1f);
                    entry.containerRect.pivot = new Vector2(0.5f, 0.5f);
                    entry.containerRect.localPosition = slideCompletionOverlayPosition;
                    entry.containerRect.anchoredPosition = new Vector2(slideCompletionOverlayPosition.x, slideCompletionOverlayPosition.y);
                    entry.containerRect.sizeDelta = Vector2.zero;

                    // 1. Static Framing Ring (matching GuideTour ring)
                    var staticRingObj = new GameObject("StaticRing");
                    staticRingObj.transform.SetParent(entry.containerRect, false);
                    entry.staticRingRect = staticRingObj.AddComponent<RectTransform>();
                    entry.staticRingRect.anchorMin = new Vector2(0.5f, 0.5f);
                    entry.staticRingRect.anchorMax = new Vector2(0.5f, 0.5f);
                    entry.staticRingRect.pivot = new Vector2(0.5f, 0.5f);
                    entry.staticRingRect.anchoredPosition = Vector2.zero;
                    entry.staticRingImage = staticRingObj.AddComponent<Image>();
                    entry.staticRingImage.raycastTarget = false;
                    entry.staticRingImage.sprite = spotlightRingSprite;
                    entry.staticRingImage.type = Image.Type.Sliced;
                    entry.staticRingImage.pixelsPerUnitMultiplier = 2f;
                    entry.staticRingImage.color = pulseColor;

                    // 2. Pulse Wave 1 (expanding ripple)
                    var wave1Obj = new GameObject("PulseWave1");
                    wave1Obj.transform.SetParent(entry.containerRect, false);
                    entry.pulseWave1Rect = wave1Obj.AddComponent<RectTransform>();
                    entry.pulseWave1Rect.anchorMin = new Vector2(0.5f, 0.5f);
                    entry.pulseWave1Rect.anchorMax = new Vector2(0.5f, 0.5f);
                    entry.pulseWave1Rect.pivot = new Vector2(0.5f, 0.5f);
                    entry.pulseWave1Rect.anchoredPosition = Vector2.zero;
                    entry.pulseWave1Image = wave1Obj.AddComponent<Image>();
                    entry.pulseWave1Image.raycastTarget = false;
                    entry.pulseWave1Image.sprite = spotlightRingSprite;
                    entry.pulseWave1Image.type = Image.Type.Sliced;
                    entry.pulseWave1Image.pixelsPerUnitMultiplier = 2f;
                    entry.pulseWave1Image.color = pulseColor;

                    // 3. Pulse Wave 2 (interleaved cascading ripple)
                    var wave2Obj = new GameObject("PulseWave2");
                    wave2Obj.transform.SetParent(entry.containerRect, false);
                    entry.pulseWave2Rect = wave2Obj.AddComponent<RectTransform>();
                    entry.pulseWave2Rect.anchorMin = new Vector2(0.5f, 0.5f);
                    entry.pulseWave2Rect.anchorMax = new Vector2(0.5f, 0.5f);
                    entry.pulseWave2Rect.pivot = new Vector2(0.5f, 0.5f);
                    entry.pulseWave2Rect.anchoredPosition = Vector2.zero;
                    entry.pulseWave2Image = wave2Obj.AddComponent<Image>();
                    entry.pulseWave2Image.raycastTarget = false;
                    entry.pulseWave2Image.sprite = spotlightRingSprite;
                    entry.pulseWave2Image.type = Image.Type.Sliced;
                    entry.pulseWave2Image.pixelsPerUnitMultiplier = 2f;
                    entry.pulseWave2Image.color = pulseColor;

                    entry.containerObj.transform.SetAsLastSibling();
                }

                if (entry.containerObj != null)
                {
                    entry.containerObj.SetActive(false);
                }
            }

            isPulsing = false;
        }

        private void BindOverlayComponents(PulseButtonEntry entry)
        {
            if (entry == null || entry.containerRect == null) return;

            var sr = entry.containerRect.Find("StaticRing");
            if (sr != null)
            {
                entry.staticRingRect = sr.GetComponent<RectTransform>();
                entry.staticRingImage = sr.GetComponent<Image>();
            }

            var w1 = entry.containerRect.Find("PulseWave1");
            if (w1 != null)
            {
                entry.pulseWave1Rect = w1.GetComponent<RectTransform>();
                entry.pulseWave1Image = w1.GetComponent<Image>();
            }

            var w2 = entry.containerRect.Find("PulseWave2");
            if (w2 != null)
            {
                entry.pulseWave2Rect = w2.GetComponent<RectTransform>();
                entry.pulseWave2Image = w2.GetComponent<Image>();
            }
        }

        private void OnSlideChanged()
        {
            int newIndex = ATPL_MasterController.Instance != null ? ATPL_MasterController.Instance.CurrentSceneIndex : 0;
            if (newIndex == currentActiveSlideIndex)
            {
                // Slide index has NOT changed! Do not reset state.
                UpdatePulseState();
                return;
            }

            currentActiveSlideIndex = newIndex;

            // Reset flag cleanly for new slide
            hasInteractedWithSlide = false;

            UpdatePulseState();
        }

        private void OnRequirementStateChanged()
        {
            if (ATPL_MasterController.Instance != null && ATPL_MasterController.Instance.HasInteractedWithCurrentSlide)
            {
                hasInteractedWithSlide = true;
            }
            UpdatePulseState();
        }

        private void HandleGlobalButtonClicked()
        {
            // Any UI button clicked on the slide counts as user interaction
            if (!hasInteractedWithSlide)
            {
                NotifySlideInteracted();
            }
        }

        private void OnTourEnded()
        {
            UpdatePulseState();
        }

        public void NotifySlideInteracted()
        {
            hasInteractedWithSlide = true;
            if (ATPL_MasterController.Instance != null)
            {
                ATPL_MasterController.Instance.MarkSlideInteraction();
            }
            UpdatePulseState();
        }

        public void UpdatePulseState()
        {
            if (pulseEntries.Count == 0 || pulseEntries[0].containerObj == null)
            {
                SetupPulseOverlays();
            }

            // 1. Don't pulse during intro sequence
            if (ATPL_CinematicIntroController.IsIntroActive)
            {
                SetPulsing(false);
                return;
            }

            // 2. Don't pulse while GuideTour is actively running
            if (GuideTour.IsActive)
            {
                SetPulsing(false);
                return;
            }

            // 3. Check if MasterController has a next step available (don't pulse on closing screen)
            bool isClosingOpen = ATPL_UIManager.Instance != null && ATPL_UIManager.Instance.IsClosingPanelActive;
            if (isClosingOpen)
            {
                SetPulsing(false);
                return;
            }

            // 4. Source of truth sync with MasterController
            if (ATPL_MasterController.Instance != null && ATPL_MasterController.Instance.HasInteractedWithCurrentSlide)
            {
                hasInteractedWithSlide = true;
            }

            // 5. Determine whether to pulse based on the selected Inspector HighlightMode
            bool shouldPulse = (highlightMode == NextButtonHighlightMode.Continuous) || hasInteractedWithSlide;

            SetPulsing(shouldPulse);
        }

        public void SetPulsing(bool active)
        {
            if (isPulsing == active) return;
            isPulsing = active;

            for (int i = 0; i < pulseEntries.Count; i++)
            {
                var entry = pulseEntries[i];
                if (entry == null) continue;

                if (entry.containerObj != null)
                {
                    entry.containerObj.SetActive(active);
                    if (active && entry.containerRect != null)
                    {
                        entry.containerRect.localPosition = slideCompletionOverlayPosition;
                        entry.containerRect.anchoredPosition = new Vector2(slideCompletionOverlayPosition.x, slideCompletionOverlayPosition.y);
                        entry.containerObj.transform.SetAsLastSibling();
                    }
                }

                if (!active && entry.buttonHighlightGraphic != null)
                {
                    entry.buttonHighlightGraphic.canvasRenderer.SetAlpha(0f);
                }
            }
        }

        private void Update()
        {
#if UNITY_EDITOR
            UpdateEditorDebug();
#endif

            if (!isPulsing) return;

            float time = Time.unscaledTime;

            // Ripple Phase 1 & 2
            float p1 = Mathf.Repeat(time * pulseFrequency, 1f);
            float p2 = Mathf.Repeat(time * pulseFrequency + 0.5f, 1f);

            float grow1 = 4f + p1 * maxGrowPixels;
            float grow2 = 4f + p2 * maxGrowPixels;

            Color c1 = pulseColor;
            c1.a = (1f - p1) * 0.85f;

            Color c2 = pulseColor;
            c2.a = (1f - p2) * 0.70f;

            float ringBreathAlpha = 0.82f + Mathf.Sin(time * 4f) * 0.18f;
            Color ringColor = pulseColor;
            ringColor.a = ringBreathAlpha;

            float buttonFaceAlpha = 0.22f + Mathf.Sin(time * 4.5f) * 0.18f;

            for (int i = 0; i < pulseEntries.Count; i++)
            {
                var entry = pulseEntries[i];
                if (entry == null || entry.buttonRect == null || entry.containerRect == null) continue;

                // Explicitly lock Next button slide completion overlay position to Vector3(502, -41, 0)
                entry.containerRect.localPosition = slideCompletionOverlayPosition;
                entry.containerRect.anchoredPosition = new Vector2(slideCompletionOverlayPosition.x, slideCompletionOverlayPosition.y);
                entry.containerRect.SetAsLastSibling();

                float btnW = entry.buttonRect.rect.width > 0 ? entry.buttonRect.rect.width : 64f;
                float btnH = entry.buttonRect.rect.height > 0 ? entry.buttonRect.rect.height : 64f;

                // 1. Static Framing Ring
                if (entry.staticRingRect != null && entry.staticRingImage != null)
                {
                    entry.staticRingRect.sizeDelta = new Vector2(btnW + 8f, btnH + 8f);
                    entry.staticRingImage.color = ringColor;
                }

                // 2. Pulse Wave 1
                if (entry.pulseWave1Rect != null && entry.pulseWave1Image != null)
                {
                    entry.pulseWave1Rect.sizeDelta = new Vector2(btnW + grow1 * 2f, btnH + grow1 * 2f);
                    entry.pulseWave1Image.color = c1;
                }

                // 3. Pulse Wave 2
                if (entry.pulseWave2Rect != null && entry.pulseWave2Image != null)
                {
                    entry.pulseWave2Rect.sizeDelta = new Vector2(btnW + grow2 * 2f, btnH + grow2 * 2f);
                    entry.pulseWave2Image.color = c2;
                }

                // 4. Subtle inner button face breathing
                if (entry.buttonHighlightGraphic != null)
                {
                    entry.buttonHighlightGraphic.canvasRenderer.SetAlpha(buttonFaceAlpha);
                }
            }
        }

#if UNITY_EDITOR
        private void UpdateEditorDebug()
        {
            // Press 'P' in Play Mode to toggle pulse on/off for instant visual verification
            if (Input.GetKeyDown(KeyCode.P))
            {
                Debug.Log($"[NextButtonPulse] Debug Key 'P' toggled pulse. Was: {isPulsing}");
                SetPulsing(!isPulsing);
            }
            // Press 'O' to simulate slide interaction
            if (Input.GetKeyDown(KeyCode.O))
            {
                Debug.Log("[NextButtonPulse] Debug Key 'O' triggered Slide Interaction");
                NotifySlideInteracted();
            }
        }
#endif

        private static Sprite CreateProceduralRingSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float center = (size - 1) * 0.5f;
            float outerR = center - 2f;
            float innerR = outerR - 10f;

            Color[] cols = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    if (dist >= innerR - 2f && dist <= outerR + 2f)
                    {
                        float alphaOuter = Mathf.Clamp01((outerR + 2f - dist) / 2f);
                        float alphaInner = Mathf.Clamp01((dist - (innerR - 2f)) / 2f);
                        float a = Mathf.Min(alphaOuter, alphaInner);
                        cols[y * size + x] = new Color(1f, 1f, 1f, a);
                    }
                    else
                    {
                        cols[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(32, 32, 32, 32));
        }
    }
}
