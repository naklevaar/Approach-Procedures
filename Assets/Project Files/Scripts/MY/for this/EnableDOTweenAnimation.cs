using UnityEngine;
using DG.Tweening;

public class EnableDOTweenAnimation : MonoBehaviour
{
    [Header("Animation Target")]
    [SerializeField] private Transform target;

    [Header("Position")]
    [SerializeField] private bool animatePosition = false;
    [SerializeField] private Vector3 targetPosition;
    [SerializeField] private float positionDuration = 1f;

    [Header("Rotation")]
    [SerializeField] private bool animateRotation = false;
    [SerializeField] private Vector3 targetRotation;
    [SerializeField] private float rotationDuration = 1f;

    [Header("Scale")]
    [SerializeField] private bool animateScale = false;
    [SerializeField] private Vector3 targetScale = Vector3.one;
    [SerializeField] private float scaleDuration = 1f;

    [Header("DOTween Settings")]
    [SerializeField] private Ease ease = Ease.OutQuad;
    [SerializeField] private float delay = 0f;

    private void Awake()
    {
        if (target == null)
            target = transform;
    }

    private void OnEnable()
    {
        PlayAnimation();
    }

    private void PlayAnimation()
    {
        if (target == null)
            target = transform;

        // Kill previous tweens on this object
        target.DOKill();

        // Position
        if (animatePosition)
        {
            target.DOLocalMove(targetPosition, positionDuration)
                .SetEase(ease)
                .SetDelay(delay);
        }

        // Rotation
        if (animateRotation)
        {
            target.DOLocalRotate(targetRotation, rotationDuration)
                .SetEase(ease)
                .SetDelay(delay);
        }

        // Scale
        if (animateScale)
        {
            target.DOScale(targetScale, scaleDuration)
                .SetEase(ease)
                .SetDelay(delay);
        }
    }
}