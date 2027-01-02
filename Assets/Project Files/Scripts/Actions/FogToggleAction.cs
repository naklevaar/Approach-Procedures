using System;
using UnityEngine;
using DG.Tweening;
using TutorialFramework.Core;

namespace TutorialFramework.Actions
{
    /// <summary>
    /// Enables or disables Unity's environment fog and coordinates the Directional Light.
    /// In low-visibility demonstrations, fog effect is realistic when Directional Light is OFF.
    /// In clear instructional slides, fog is OFF and Directional Light is ON.
    /// </summary>
    [Serializable]
    public class FogToggleAction : TutorialAction
    {
        [Header("Fog State")]
        public bool enableFog = true;

        [Header("Fog Settings (applied when Enable Fog is true)")]
        public Color fogColor = new Color(0.502f, 0.502f, 0.502f, 1f);
        public FogMode fogMode = FogMode.ExponentialSquared;
        [Tooltip("Standard atmospheric fog density for this project's scale.")]
        public float fogDensity = 0.0002f;
        public float fogStartDistance = 0f;
        public float fogEndDistance = 300f;

        [Header("Directional Light Coordination")]
        [Tooltip("If true, coordinates the directional light with fog: turns it off during fog, and back on when clear.")]
        public bool controlDirectionalLight = true;
        [Tooltip("Active state for the directional light when this action executes.")]
        public bool directionalLightActive = false;
        [Tooltip("Optional GameObject or TutorialObject ID for the directional light.")]
        public string directionalLightId = "Directional Light";

        [Header("Animate Density In (optional)")]
        public bool animateDensityIn = false;
        public float animateDuration = 2f;

        [Header("Reset Behaviour")]
        [Tooltip("When this slide is torn down, turn fog off and restore Directional Light. Prevents lingering fog on the next slide.")]
        public bool disableFogOnReset = true;

        private Tween densityTween;

        public override void Execute(TutorialContext context, Action onComplete)
        {
            // Kill any prior tween
            if (densityTween != null && densityTween.IsActive())
            {
                densityTween.Kill();
                densityTween = null;
            }

            if (!enableFog)
            {
                RenderSettings.fog = false;
                if (controlDirectionalLight)
                {
                    SetDirectionalLightActive(context, true);
                }
                onComplete?.Invoke();
                return;
            }

            RenderSettings.fog = true;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogMode = fogMode;
            RenderSettings.fogStartDistance = fogStartDistance;
            RenderSettings.fogEndDistance = fogEndDistance;

            if (controlDirectionalLight)
            {
                SetDirectionalLightActive(context, directionalLightActive);
            }

            if (animateDensityIn && animateDuration > 0f)
            {
                RenderSettings.fogDensity = 0f;
                densityTween = DOTween.To(
                    () => RenderSettings.fogDensity,
                    x => RenderSettings.fogDensity = x,
                    fogDensity,
                    animateDuration
                ).SetEase(Ease.OutQuad).OnComplete(() =>
                {
                    densityTween = null;
                    onComplete?.Invoke();
                });
            }
            else
            {
                RenderSettings.fogDensity = fogDensity;
                onComplete?.Invoke();
            }
        }

        public override void ResetAction(TutorialContext context)
        {
            if (densityTween != null && densityTween.IsActive())
            {
                densityTween.Kill();
                densityTween = null;
            }

            if (disableFogOnReset)
            {
                RenderSettings.fog = false;
                if (controlDirectionalLight)
                {
                    SetDirectionalLightActive(context, true);
                }
            }
        }

        public override void FastForward(TutorialContext context)
        {
            ResetAction(context);

            if (enableFog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogMode = fogMode;
                RenderSettings.fogDensity = fogDensity;
                RenderSettings.fogStartDistance = fogStartDistance;
                RenderSettings.fogEndDistance = fogEndDistance;

                if (controlDirectionalLight)
                {
                    SetDirectionalLightActive(context, directionalLightActive);
                }
            }
            else
            {
                RenderSettings.fog = false;
                if (controlDirectionalLight)
                {
                    SetDirectionalLightActive(context, true);
                }
            }
        }

        private void SetDirectionalLightActive(TutorialContext context, bool active)
        {
            var light = FindDirectionalLight(context);
            if (light != null)
            {
                light.gameObject.SetActive(active);
                light.enabled = active;
            }
        }

        private Light FindDirectionalLight(TutorialContext context)
        {
            if (!string.IsNullOrWhiteSpace(directionalLightId))
            {
                var tutObj = TutorialObjectRegistry.Get(directionalLightId);
                if (tutObj != null && tutObj.TryGetComponent<Light>(out var l1))
                    return l1;

                var go = GameObject.Find(directionalLightId);
                if (go != null && go.TryGetComponent<Light>(out var l2))
                    return l2;
            }

            if (RenderSettings.sun != null)
                return RenderSettings.sun;

#if UNITY_2023_1_OR_NEWER
            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            var lights = UnityEngine.Object.FindObjectsOfType<Light>(true);
#endif
            foreach (var l in lights)
            {
                if (l != null && l.type == LightType.Directional)
                    return l;
            }
            return null;
        }
    }
}