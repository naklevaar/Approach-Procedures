using UnityEngine;
using System.Collections;

/// <summary>
/// Drop this on ANY UI GameObject (must have a RectTransform) to give it an
/// automatic entrance animation every time it's activated — no code changes
/// needed anywhere else. Works with existing SetActive(true) calls, since
/// Unity calls OnEnable() automatically whenever a GameObject is activated.
///
/// Pick the animation style per-instance in the Inspector: "Pop" (the
/// original scale-up bounce) or "Slide From Left" (slides in horizontally
/// to its resting position). Existing objects using this component keep
/// working exactly as before — Pop is still the default.
///
/// Typical uses: correct/wrong feedback panels, popup panels, notification
/// badges — anything already being shown via SetActive(true).
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class UIPopAnimator : MonoBehaviour
{
    public enum Style
    {
        Pop,
        SlideFromLeft
    }

    [Tooltip("Which entrance animation to play.")]
    [SerializeField] private Style style = Style.Pop;

    [Tooltip("How long the animation takes, in seconds.")]
    [SerializeField] private float duration = 0.25f;

    [Tooltip("Slide From Left only: how many pixels to the left of its resting position this starts from.")]
    [SerializeField] private float slideDistance = 400f;

    private RectTransform rt;
    private Vector3 originalScale;
    private Vector2 originalAnchoredPosition;
    private Coroutine routine;

    private void Awake()
    {
        rt = GetComponent<RectTransform>();
        // Captured once, authoritatively — so rapid re-toggling never corrupts
        // the "resting" scale/position this should always settle back to.
        originalScale = rt.localScale;
        originalAnchoredPosition = rt.anchoredPosition;
    }

    private void OnEnable()
    {
        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(style == Style.SlideFromLeft ? PlaySlideFromLeft() : PlayPop());
    }

    private IEnumerator PlayPop()
    {
        rt.localScale = Vector3.zero;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rt.localScale = originalScale * EaseOutBack(t);
            yield return null;
        }

        rt.localScale = originalScale;
    }

    private IEnumerator PlaySlideFromLeft()
    {
        rt.localScale = originalScale; // this style doesn't touch scale

        Vector2 startPos = originalAnchoredPosition - new Vector2(slideDistance, 0f);
        rt.anchoredPosition = startPos;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rt.anchoredPosition = Vector2.Lerp(startPos, originalAnchoredPosition, EaseOutCubic(t));
            yield return null;
        }

        rt.anchoredPosition = originalAnchoredPosition;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float tm1 = t - 1f;
        return 1f + c3 * tm1 * tm1 * tm1 + c1 * tm1 * tm1;
    }

    private static float EaseOutCubic(float t)
    {
        float tm1 = t - 1f;
        return 1f + tm1 * tm1 * tm1;
    }
}