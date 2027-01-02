using UnityEngine;
using DG.Tweening;

namespace CameraSystem
{
    [CreateAssetMenu(fileName = "CP_NewPreset", menuName = "Atmospheric Learning/Camera Preset", order = 10)]
    public class CameraPreset : ScriptableObject
    {
        [Header("TRANSFORM CONFIGURATION")]
        [Tooltip("Target world position of the camera.")]
        public Vector3 position = new Vector3(0f, 2f, -10f);

        [Tooltip("Target world rotation (Euler angles in degrees).")]
        public Vector3 rotation = Vector3.zero;

        [Header("PROJECTION")]
        [Tooltip("Field of view in degrees for perspective mode.")]
        [Range(10f, 120f)]
        public float fieldOfView = 60f;

        [Tooltip("Whether this preset uses orthographic projection.")]
        public bool isOrthographic = false;

        [Tooltip("Orthographic size when isOrthographic is true.")]
        public float orthographicSize = 5f;

        [Header("TRANSITION")]
        [Tooltip("Duration of smooth DOTween transition in seconds.")]
        [Range(0.1f, 10f)]
        public float transitionDuration = 1.5f;

        [Tooltip("DOTween easing curve for position, rotation, and FOV interpolation.")]
        public Ease easeType = Ease.InOutCubic;

        [Header("DESCRIPTION & NOTES")]
        [TextArea(2, 4)]
        public string notes = "Station camera viewpoint";
    }
}
