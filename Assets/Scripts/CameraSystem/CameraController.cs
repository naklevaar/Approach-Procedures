using System;
using UnityEngine;
using DG.Tweening;

namespace CameraSystem
{
    [AddComponentMenu("Atmospheric Learning/Camera Controller")]
    public class CameraController : MonoBehaviour
    {
        [Header("CAMERA REFERENCE")]
        [Tooltip("The camera component to be manipulated. If unassigned, will use Camera.main.")]
        [SerializeField] private Camera targetCamera;

        [Header("DEFAULT PRESET")]
        [Tooltip("Fallback or default camera preset to return to.")]
        [SerializeField] private CameraPreset defaultPreset;

        [Header("RUNTIME STATUS (READ ONLY)")]
        [SerializeField] private CameraPreset currentPreset;
        [SerializeField] private bool isTransitioning = false;

        private Tweener positionTweener;
        private Tweener rotationTweener;
        private Tweener fovTweener;
        private Tweener orthoSizeTweener;

        public event Action<CameraPreset> OnTransitionStarted;
        public event Action<CameraPreset> OnTransitionCompleted;

        public Camera TargetCamera => targetCamera;
        public CameraPreset CurrentPreset => currentPreset;
        public bool IsTransitioning => isTransitioning;

        private void Awake()
        {
            if (targetCamera == null || targetCamera.gameObject.name.IndexOf("Gauge", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                // Explicitly look for the main scene camera, never the PiP GaugeCamera
                Camera[] cams = FindObjectsByType<Camera>(FindObjectsSortMode.None);
                foreach (var cam in cams)
                {
                    if (cam.gameObject.name.IndexOf("Gauge", StringComparison.OrdinalIgnoreCase) < 0 && cam.targetTexture == null)
                    {
                        targetCamera = cam;
                        break;
                    }
                }

                if (targetCamera == null)
                {
                    targetCamera = Camera.main;
                }
            }
        }

        private void Start()
        {
            if (defaultPreset != null && targetCamera != null)
            {
                SetCameraImmediate(defaultPreset);
            }
        }

        /// <summary>
        /// Smoothly animates the target camera to the position, rotation, and FOV defined in the preset.
        /// </summary>
        public void MoveToPreset(CameraPreset preset)
        {
            if (preset == null)
            {
                Debug.LogWarning("[CameraController] MoveToPreset called with null preset.");
                return;
            }

            MoveToPreset(preset, preset.transitionDuration);
        }

        /// <summary>
        /// Smoothly animates the target camera to the preset with an explicit duration override.
        /// </summary>
        public void MoveToPreset(CameraPreset preset, float durationOverride)
        {
            if (preset == null)
            {
                Debug.LogWarning("[CameraController] MoveToPreset called with null preset.");
                return;
            }

            if (targetCamera == null)
            {
                Debug.LogError("[CameraController] Cannot move camera: targetCamera is null.");
                return;
            }

            // Cancel any active tweens safely before launching new motion
            KillActiveTweens();

            currentPreset = preset;
            isTransitioning = true;
            OnTransitionStarted?.Invoke(preset);

            float dur = Mathf.Max(0.01f, durationOverride);
            Ease ease = preset.easeType;

            // Animate position
            positionTweener = targetCamera.transform.DOMove(preset.position, dur)
                .SetEase(ease);

            // Animate rotation (using quaternion Euler)
            rotationTweener = targetCamera.transform.DORotate(preset.rotation, dur)
                .SetEase(ease);

            // Animate projection mode and FOV / orthographic size
            if (preset.isOrthographic)
            {
                targetCamera.orthographic = true;
                orthoSizeTweener = DOTween.To(
                    () => targetCamera.orthographicSize,
                    x => targetCamera.orthographicSize = x,
                    preset.orthographicSize,
                    dur
                ).SetEase(ease);
            }
            else
            {
                targetCamera.orthographic = false;
                fovTweener = targetCamera.DOFieldOfView(preset.fieldOfView, dur)
                    .SetEase(ease);
            }

            // Hook completion on the primary position tweener
            positionTweener.OnComplete(() =>
            {
                isTransitioning = false;
                OnTransitionCompleted?.Invoke(preset);
            });
        }

        /// <summary>
        /// Immediately snaps camera transform and projection to the preset without tweening.
        /// </summary>
        public void SetCameraImmediate(CameraPreset preset)
        {
            if (preset == null || targetCamera == null) return;

            KillActiveTweens();

            currentPreset = preset;
            isTransitioning = false;

            targetCamera.transform.position = preset.position;
            targetCamera.transform.eulerAngles = preset.rotation;
            targetCamera.orthographic = preset.isOrthographic;

            if (preset.isOrthographic)
            {
                targetCamera.orthographicSize = preset.orthographicSize;
            }
            else
            {
                targetCamera.fieldOfView = preset.fieldOfView;
            }
        }

        /// <summary>
        /// Transitions the camera back to the assigned default preset.
        /// </summary>
        public void ReturnToDefault()
        {
            if (defaultPreset != null)
            {
                MoveToPreset(defaultPreset);
            }
        }

        /// <summary>
        /// Halts any active camera transitions immediately in place.
        /// </summary>
        public void StopTransition()
        {
            KillActiveTweens();
            isTransitioning = false;
        }

        private void KillActiveTweens()
        {
            if (positionTweener != null && positionTweener.IsActive()) positionTweener.Kill();
            if (rotationTweener != null && rotationTweener.IsActive()) rotationTweener.Kill();
            if (fovTweener != null && fovTweener.IsActive()) fovTweener.Kill();
            if (orthoSizeTweener != null && orthoSizeTweener.IsActive()) orthoSizeTweener.Kill();
        }

        private void OnDestroy()
        {
            KillActiveTweens();
        }
    }
}
