using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MHCockpit.ModuleUI
{
    /// <summary>
    /// Subtle interaction feedback for an existing control: hover glow + slight scale (pointer devices), press/release
    /// scale, one click sound per activation, and a dimmed look while not interactable. Tweens use unscaled time and
    /// never delay the click itself, so touch input stays immediate.
    /// </summary>
    public class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Selectable selectable;
        public RectTransform scaleTarget;
        [Tooltip("Optional overlay graphic faded in on hover (e.g. an accent outline).")]
        public Graphic hoverGlow;
        [Tooltip("Colour of the hover glow (the glow graphic is kept transparent in edit mode).")]
        public Color hoverColor = new Color(0.89411765f, 0.7058824f, 0.24313726f, 0.2f);
        public CanvasGroup canvasGroup;
        public float hoverScale = 1.03f;
        public float pressScale = 0.96f;
        public float tweenTime = 0.12f;
        [Range(0f, 1f)] public float disabledAlpha = 0.45f;
        public bool playClickSound = true;
        [Tooltip("Sliders click on press instead of on release.")]
        public bool clickOnPress = false;

        /// <summary>A button was clicked (projects play their click sound here).</summary>
        public static event System.Action Clicked;
        /// <summary>The player pressed something (projects use it, e.g., to unlock audio on the web).</summary>
        public static event System.Action Gesture;

        static void RaiseClicked() => Clicked?.Invoke();

        bool hovered, pressed;
        float hoverAmount;
        Vector3 baseScale = Vector3.one;
        bool hookedButton;

        void Awake()
        {
            if (selectable == null) selectable = GetComponent<Selectable>();
            if (scaleTarget == null) scaleTarget = transform as RectTransform;
            if (scaleTarget != null) baseScale = scaleTarget.localScale;
            if (hoverGlow != null)
            {
                UILook.SetColor(hoverGlow, hoverColor);
                hoverGlow.canvasRenderer.SetAlpha(0f);
            }
            var button = selectable as Button;
            if (button != null && playClickSound && !clickOnPress)
            {
                button.onClick.AddListener(RaiseClicked);
                hookedButton = true;
            }
        }

        void OnDestroy()
        {
            if (hookedButton && selectable is Button b) b.onClick.RemoveListener(RaiseClicked);
        }

        bool Interactable => selectable == null || selectable.IsInteractable();

        public void OnPointerEnter(PointerEventData e)
        {
            // On touch screens enter/exit bracket the press, so the glow simply accompanies the tap.
            hovered = true;
        }

        public void OnPointerExit(PointerEventData e)
        {
            hovered = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!Interactable) return;
            pressed = true;
            Gesture?.Invoke();
            if (playClickSound && (clickOnPress || !(selectable is Button))) RaiseClicked();
        }

        public void OnPointerUp(PointerEventData e)
        {
            pressed = false;
        }

        void OnDisable()
        {
            hovered = pressed = false;
            hoverAmount = 0f;
            if (scaleTarget != null) scaleTarget.localScale = baseScale;
            if (hoverGlow != null) hoverGlow.canvasRenderer.SetAlpha(0f);
        }

        void Update()
        {
            bool interactable = Interactable;
            if (canvasGroup != null)
            {
                float a = interactable ? 1f : disabledAlpha;
                if (!Mathf.Approximately(canvasGroup.alpha, a)) canvasGroup.alpha = a;
            }

            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime / Mathf.Max(0.01f, tweenTime) * 3f);
            float targetHover = hovered && interactable ? 1f : 0f;
            if (Mathf.Abs(hoverAmount - targetHover) > 0.002f)
            {
                hoverAmount = Mathf.Lerp(hoverAmount, targetHover, k);
                if (Mathf.Abs(hoverAmount - targetHover) <= 0.002f) hoverAmount = targetHover;
                if (hoverGlow != null) hoverGlow.canvasRenderer.SetAlpha(hoverAmount);
            }

            if (scaleTarget != null)
            {
                float s = pressed && interactable ? pressScale : Mathf.Lerp(1f, hoverScale, hoverAmount);
                var target = baseScale * s;
                var current = scaleTarget.localScale;
                // Only touch the transform while animating, so idle buttons never dirty the canvas.
                if ((current - target).sqrMagnitude > 1e-7f)
                    scaleTarget.localScale = (current - target).sqrMagnitude < 1e-5f ? target : Vector3.Lerp(current, target, k);
            }
        }
    }
}
