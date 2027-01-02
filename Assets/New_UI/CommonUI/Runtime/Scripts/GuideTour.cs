using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && MHC_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MHCockpit.ModuleUI
{
    /// <summary>
    /// Controls tour for the shared module UI: a welcome card, then one tip per control (the screen dims, a rounded
    /// spotlight with a cyan ring glides to the control and a callout card explains it), then a finish card.
    /// Tips marked "in menu" open the hamburger drawer first and the tour closes it again at the end.
    /// Only the card's Back / Next / Skip work while it runs (the highlighted control itself is not clickable) and the
    /// simulation is paused. Plays once automatically on first launch; replay from the menu's Guide item.
    /// Keys: → / Enter next, ← back, Esc skip. The wording is module-neutral so the same tips fit every module.
    /// </summary>
    public class GuideTour : MonoBehaviour
    {
        [Serializable]
        public class Tip
        {
            public string section = "Navigation";
            public string title;
            [TextArea] public string body;
            [TextArea] public string hint;
            public RectTransform target;
            [Tooltip("Open the hamburger drawer for this tip.")]
            public bool inMenu;
            [Tooltip("Space between the control and the spotlight edge.")]
            public float padding = 8f;
            [Tooltip("Use the round spotlight (round buttons) instead of the soft rectangle.")]
            public bool round;
        }

        public HamburgerMenu menu;
        public Tip[] tips = new Tip[0];

        [Header("Layer")]
        [Tooltip("Everything the tour draws; shown only while it runs. Must cover the whole canvas and render last.")]
        public CanvasGroup layer;
        public RectTransform space;

        [Header("Spotlight")]
        public RectTransform veilTop, veilBottom, veilLeft, veilRight;
        public Image holeCorners;
        public Image ring, pulse;
        public Sprite cornerSoft, cornerRound, ringSoft, ringRound;
        [Tooltip("Corner radius (canvas px) the soft / round sprites were made for, at 2x.")]
        public float softRadius = 14f, roundRadius = 38f;

        [Header("Tip card")]
        public CanvasGroup card;
        public RectTransform cardRect;
        public TMP_Text eyebrow, title, body, hint;
        public RectTransform hintBox;
        public RectTransform dotRow;
        public Sprite dotSprite;
        public RectTransform actions;
        public Button skipButton, backButton, nextButton;
        public TMP_Text nextLabel;
        public RectTransform arrow;

        [Header("Welcome / finish card")]
        public CanvasGroup introCard;
        public Image introIcon;
        public Sprite welcomeSprite, finishSprite;
        public Color welcomeIconColor = Color.white, finishIconColor = new Color(0.18f, 0.88f, 0.48f);
        public TMP_Text introEyebrow, introTitle, introBody, introHint;
        public Button introSkip, introPrimary;
        public TMP_Text introPrimaryLabel;

        [Header("Behaviour")]
        public bool autoStartFirstTime = true;
        public string seenPrefKey = "Guide.Seen";
        public float autoStartDelay = 1.2f;
        public float glideSharpness = 12f;
        public float fadeTime = 0.2f;
        [Tooltip("How far the dimming reaches past the layout area (safe area) to cover notches.")]
        public float veilBleed = 400f;
        public float cardWidth = 460f;

        [Header("Colours")]
        public Color dotDone = new Color(0.18f, 0.88f, 0.48f);
        public Color dotCurrent = new Color(0.945f, 0.761f, 0.012f); // #f1c203
        public Color dotRest = new Color(0.231f, 0.224f, 0.235f, 0.85f); // #3b393c
        [Tooltip("Optional baked dot sprites per state (shown untinted); empty = dotSprite tinted with the colours above.")]
        public Sprite dotDoneSprite, dotCurrentSprite, dotRestSprite;

        public static bool IsActive => active != null && active.running;
        public static GuideTour Active => active;
        public static bool SuppressAutoStart = false;
        public static event Action OnTourEnded;
        static GuideTour active;

        bool running;
        int index;
        Rect hole;
        Vector2 cardPos, arrowPos;
        bool snap;
        float layerAlpha, cardAlpha, introAlpha;
        float savedTimeScale = 1f;
        bool savedAudioPause;
        [Tooltip("One dot per tip, built into the scene.")]
        public Image[] dots = new Image[0];

        void Awake()
        {
            active = this;
            if (skipButton != null) skipButton.onClick.AddListener(EndTour);
            if (backButton != null) backButton.onClick.AddListener(() => Show(index - 1));
            if (nextButton != null) nextButton.onClick.AddListener(() => Show(index + 1));
            if (introSkip != null) introSkip.onClick.AddListener(EndTour);
            if (introPrimary != null) introPrimary.onClick.AddListener(() => { if (index < 0) Show(0); else EndTour(); });
            if (layer != null) layer.gameObject.SetActive(false);
        }

        void Start()
        {
            if (autoStartFirstTime && !SuppressAutoStart && PlayerPrefs.GetInt(seenPrefKey, 0) == 0) StartCoroutine(AutoStart());
        }

        void OnDestroy()
        {
            if (running) RestorePause();
            if (active == this) active = null;
        }

        IEnumerator AutoStart()
        {
            yield return new WaitForSecondsRealtime(autoStartDelay);
            if (SuppressAutoStart) yield break;
            // Wait until any intro overlay / hidden parent CanvasGroup finishes revealing the Module UI
            var parentCg = transform.parent != null ? transform.parent.GetComponentInParent<CanvasGroup>() : null;
            while ((parentCg != null && parentCg.alpha < 0.9f) || Time.timeScale <= 0.01f)
            {
                yield return null;
            }
            if (!running && !HamburgerMenu.IsOpen) StartTour();
        }

        // ---------- Flow ----------

        public void StartTour()
        {
            if (layer == null) return;
            if (running && (!layer.gameObject.activeInHierarchy || layer.alpha < 0.05f))
            {
                running = false;
            }
            if (running) return;
            running = true;
            savedTimeScale = Time.timeScale;
            savedAudioPause = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            layer.gameObject.SetActive(true);
            BringToFront();
            layer.blocksRaycasts = true;
            layer.interactable = true;
            layerAlpha = 0f;
            snap = true;
            Show(-1);
        }

        public void EndTour()
        {
            if (!running) return;
            running = false;
            if (menu != null && HamburgerMenu.IsOpen) menu.SetOpen(false);
            RestorePause();
            layer.blocksRaycasts = false;
            PlayerPrefs.SetInt(seenPrefKey, 1);
            PlayerPrefs.Save();
            OnTourEnded?.Invoke();
        }

        void RestorePause()
        {
            Time.timeScale = savedTimeScale;
            AudioListener.pause = savedAudioPause;
        }

        /// <summary>
        /// Draws the tour above everything else in the Module UI. The drawer and its dark veil move themselves to the
        /// front when they open; without this they would cover the tour (the tour looked faded out on the menu tips).
        /// Lifts the layer and each parent up to (not including) the ModuleUIRoot, e.g. Layer and the [Guide] host.
        /// </summary>
        public void BringToFront()
        {
            if (layer == null) return;
            for (var t = layer.transform; t != null && t.GetComponent<ModuleUIRoot>() == null; t = t.parent)
            {
                if (t.GetComponent<Canvas>() != null) break; // never reorder the canvas itself
                t.SetAsLastSibling();
            }
        }

        void Show(int i)
        {
            index = Mathf.Clamp(i, -1, tips.Length);
            bool intro = index < 0 || index >= tips.Length;
            if (intro)
            {
                if (menu != null && HamburgerMenu.IsOpen) menu.SetOpen(false);
                SetupIntro(index < 0);
                cardAlpha = 0f;
                return;
            }

            var tip = tips[index];
            if (menu != null && HamburgerMenu.IsOpen != tip.inMenu) menu.SetOpen(tip.inMenu);
            BringToFront(); // opening the drawer moves it to the front; keep the tour above it

            eyebrow.text = (tip.section + " · Tip " + (index + 1) + " of " + tips.Length).ToUpperInvariant();
            title.text = tip.title;
            body.text = tip.body;
            hint.text = tip.hint;
            if (backButton != null) backButton.interactable = index > 0;
            if (nextLabel != null) nextLabel.text = index == tips.Length - 1 ? "Done" : "Next";
            LayoutCard(!string.IsNullOrEmpty(tip.hint));
            RefreshDots();

            bool round = tip.round;
            float radius = round ? roundRadius : softRadius;
            if (holeCorners != null) holeCorners.sprite = round ? cornerRound : cornerSoft;
            if (ring != null) ring.sprite = round ? ringRound : ringSoft;
            if (pulse != null) pulse.sprite = round ? ringRound : ringSoft;
            _ = radius;
            cardAlpha = 0f;
        }

        void SetupIntro(bool welcome)
        {
            if (introIcon != null)
            {
                introIcon.sprite = welcome ? welcomeSprite : finishSprite;
                introIcon.color = welcome ? welcomeIconColor : finishIconColor;
            }
            introEyebrow.text = welcome ? "WELCOME" : "GUIDE COMPLETE";
            introTitle.text = welcome ? "Quick tour of the controls" : "You're all set";
            introBody.text = welcome
                ? tips.Length + " short tips on moving between steps, pausing and the menu. About a minute."
                : "You know your way around the controls. Enjoy the module!";
            introHint.text = welcome
                ? "Keys:  Enter = next  ·  Left arrow = back  ·  Esc = skip"
                : "Replay any time from  Menu  >  Session  >  <b>Guide</b>";
            if (introSkip != null) introSkip.gameObject.SetActive(welcome);
            if (introPrimaryLabel != null) introPrimaryLabel.text = welcome ? "Start tour" : "Got it";
            if (introPrimary != null)
            {
                // Two buttons on the welcome card, one centred button on the finish card
                var pr = (RectTransform)introPrimary.transform;
                pr.anchoredPosition = new Vector2(welcome ? 85f : 0f, pr.anchoredPosition.y);
            }
            introAlpha = 0f;
        }

        // ---------- Card layout ----------

        void LayoutCard(bool hasHint)
        {
            float w = cardWidth - 48f;
            float y = -22f;
            Place(eyebrow.rectTransform, 24f, y, w, 18f);
            y -= 24f;
            float th = title.GetPreferredValues(title.text, w, 0f).y;
            Place(title.rectTransform, 24f, y, w, th);
            y -= th + 6f;
            float bh = body.GetPreferredValues(body.text, w, 0f).y;
            Place(body.rectTransform, 24f, y, w, bh);
            y -= bh + 12f;
            if (hintBox != null)
            {
                hintBox.gameObject.SetActive(hasHint);
                if (hasHint)
                {
                    float hh = Mathf.Max(44f, hint.GetPreferredValues(hint.text, w - 50f, 0f).y + 20f);
                    Place(hintBox, 24f, y, w, hh);
                    y -= hh + 16f;
                }
            }
            Place(dotRow, 24f, y, w, 8f);
            y -= 8f + 16f;
            Place(actions, 24f, y, w, 48f);
            y -= 48f + 20f;
            cardRect.sizeDelta = new Vector2(cardWidth, -y);
        }

        static void Place(RectTransform r, float x, float y, float w, float h)
        {
            if (r == null) return;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
        }

        void RefreshDots()
        {
            if (dots == null) return;
            float x = 0f;
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i] == null) continue;
                // One dot per tip, built into the scene; extra dots are hidden
                dots[i].gameObject.SetActive(i < tips.Length);
                if (i >= tips.Length) continue;
                bool current = i == index;
                float w = current ? 18f : 7f;
                var r = dots[i].rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
                r.pivot = new Vector2(0f, 0.5f);
                r.sizeDelta = new Vector2(w, 7f);
                r.anchoredPosition = new Vector2(x, 0f);
                x += w + 5f;
                var baked = current ? dotCurrentSprite : i < index ? dotDoneSprite : dotRestSprite;
                if (baked != null)
                {
                    dots[i].sprite = baked;
                    dots[i].color = Color.white;
                }
                else dots[i].color = current ? dotCurrent : i < index ? dotDone : dotRest;
            }
        }

        // ---------- Per frame ----------

        void Update()
        {
            if (layer == null) return;
            float dt = Time.unscaledDeltaTime;
            float fade = dt / Mathf.Max(0.01f, fadeTime);

            layerAlpha = Mathf.MoveTowards(layerAlpha, running ? 1f : 0f, fade);
            layer.alpha = layerAlpha;
            if (!running)
            {
                if (layerAlpha <= 0f && layer.gameObject.activeSelf) layer.gameObject.SetActive(false);
                return;
            }

            HandleKeys();

            bool intro = index < 0 || index >= tips.Length;
            var R = space != null ? space.rect : ((RectTransform)layer.transform).rect;

            // Spotlight target: the live rect of the control (follows the drawer as it slides), or nothing
            Rect target;
            Tip tip = intro ? null : tips[index];
            if (tip != null && tip.target != null)
            {
                target = LocalRect(tip.target);
                target.xMin -= tip.padding; target.yMin -= tip.padding;
                target.xMax += tip.padding; target.yMax += tip.padding;
            }
            else target = new Rect(R.center, Vector2.zero);

            float k = snap ? 1f : 1f - Mathf.Exp(-glideSharpness * dt);
            hole = new Rect(Vector2.Lerp(hole.position, target.position, k), Vector2.Lerp(hole.size, target.size, k));
            ApplyHole(R, hole, tip);

            cardAlpha = Mathf.MoveTowards(cardAlpha, intro ? 0f : 1f, fade);
            introAlpha = Mathf.MoveTowards(introAlpha, intro ? 1f : 0f, fade);
            if (card != null)
            {
                card.alpha = cardAlpha;
                card.blocksRaycasts = !intro;
                card.gameObject.SetActive(!intro || cardAlpha > 0f);
            }
            if (introCard != null)
            {
                introCard.alpha = introAlpha;
                introCard.blocksRaycasts = intro;
                introCard.gameObject.SetActive(intro || introAlpha > 0f);
            }
            if (!intro) PlaceCard(R, target, tip, k);
            snap = false;
        }

        Rect LocalRect(RectTransform t)
        {
            var corners = new Vector3[4];
            t.GetWorldCorners(corners);
            var lt = space != null ? space : (RectTransform)layer.transform;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = lt.InverseTransformPoint(corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        void ApplyHole(Rect R, Rect h, Tip tip)
        {
            // The veil bleeds past the layout area so notched screens are dimmed edge to edge
            float b = veilBleed;
            SetRect(veilTop, R.xMin - b, h.yMax, R.xMax + b, R.yMax + b);
            SetRect(veilBottom, R.xMin - b, R.yMin - b, R.xMax + b, h.yMin);
            SetRect(veilLeft, R.xMin - b, h.yMin, h.xMin, h.yMax);
            SetRect(veilRight, h.xMax, h.yMin, R.xMax + b, h.yMax);

            bool visible = h.width > 2f && h.height > 2f;
            float radius = tip != null && tip.round ? roundRadius : softRadius;
            float mult = 2f * (tip != null && tip.round ? roundRadius : softRadius) / Mathf.Max(1f, Mathf.Min(radius, Mathf.Min(h.width, h.height) * 0.5f));
            if (holeCorners != null)
            {
                holeCorners.enabled = visible;
                holeCorners.pixelsPerUnitMultiplier = mult;
                SetRect(holeCorners.rectTransform, h.xMin, h.yMin, h.xMax, h.yMax);
            }
            if (ring != null)
            {
                ring.enabled = visible;
                ring.pixelsPerUnitMultiplier = mult;
                SetRect(ring.rectTransform, h.xMin - 3f, h.yMin - 3f, h.xMax + 3f, h.yMax + 3f);
            }
            if (pulse != null)
            {
                pulse.enabled = visible;
                float p = Mathf.Repeat(Time.unscaledTime * 0.8f, 1f);
                float grow = 4f + p * 14f;
                var c = pulse.color;
                c.a = (1f - p) * 0.45f;
                pulse.color = c;
                pulse.pixelsPerUnitMultiplier = mult;
                SetRect(pulse.rectTransform, h.xMin - grow, h.yMin - grow, h.xMax + grow, h.yMax + grow);
            }
        }

        static void SetRect(RectTransform r, float x0, float y0, float x1, float y1)
        {
            if (r == null) return;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = Vector2.zero;
            r.anchoredPosition = new Vector2(x0, y0);
            r.sizeDelta = new Vector2(Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0));
        }

        /// <summary>Card below the control (or above if there is no room); beside it for menu items and tall areas.</summary>
        void PlaceCard(Rect R, Rect t, Tip tip, float k)
        {
            float W = cardRect.sizeDelta.x, H = cardRect.sizeDelta.y;
            const float Gap = 34f, Margin = 24f;
            Vector2 pos, arrowAt;
            float arrowAngle;
            bool beside = tip.inMenu || t.height > 200f;
            if (beside)
            {
                float x = t.xMax + Gap + 6f;
                float top = Mathf.Clamp(t.center.y + H * 0.5f, R.yMin + Margin + H, R.yMax - Margin);
                pos = new Vector2(x, top);
                arrowAt = new Vector2(x, Mathf.Clamp(t.center.y, top - H + 30f, top - 30f));
                arrowAngle = 45f;
            }
            else
            {
                float x = Mathf.Clamp(t.xMin - 6f, R.xMin + Margin, R.xMax - Margin - W);
                float top = t.yMin - Gap;
                bool above = top - H < R.yMin + Margin;
                if (above) top = t.yMax + Gap + H;
                pos = new Vector2(x, top);
                arrowAt = new Vector2(Mathf.Clamp(t.center.x, x + 30f, x + W - 30f), above ? top - H : top);
                arrowAngle = 45f;
            }

            cardPos = snap || cardAlpha <= 0.05f ? pos : Vector2.Lerp(cardPos, pos, k);
            arrowPos = snap || cardAlpha <= 0.05f ? arrowAt : Vector2.Lerp(arrowPos, arrowAt, k);
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0f, 1f);
            cardRect.anchoredPosition = cardPos;
            if (arrow != null)
            {
                arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0.5f);
                arrow.pivot = new Vector2(0.5f, 0.5f);
                arrow.anchoredPosition = arrowPos;
                arrow.localRotation = Quaternion.Euler(0f, 0f, arrowAngle);
            }
        }

        // ---------- Keys ----------

        void HandleKeys()
        {
            bool next = false, back = false, skip = false;
#if ENABLE_INPUT_SYSTEM && MHC_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                next = kb.rightArrowKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                back = kb.leftArrowKey.wasPressedThisFrame;
                skip = kb.escapeKey.wasPressedThisFrame;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            next = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Return);
            back = Input.GetKeyDown(KeyCode.LeftArrow);
            skip = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (skip) EndTour();
            else if (next)
            {
                if (index >= tips.Length) EndTour(); // finish card
                else Show(index + 1);
            }
            else if (back && index > 0 && index < tips.Length) Show(index - 1);
        }
    }
}
