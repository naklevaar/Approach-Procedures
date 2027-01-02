using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TutorialFramework.RuntimeComponents
{
    /// Draws N LineRenderers in parallel, each from its own start to end marker.
    [DisallowMultipleComponent]
    public class MultiLineDrawer : MonoBehaviour
    {
        [Serializable]
        public class LineSetup
        {
            public LineRenderer lineRenderer;
            public Transform startPoint;
            public Transform endPoint;
        }

        [Header("Lines (up to 3 or more)")]
        public List<LineSetup> lines = new List<LineSetup>();

        [Header("Timing")]
        public float drawDuration = 1.5f;
        public AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

        private Coroutine routine;

        private void Awake()
        {
            HideAllLines();
        }

        public void DrawAll(Action onComplete = null)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(DrawAllRoutine(onComplete));
        }

        private IEnumerator DrawAllRoutine(Action onComplete)
        {
            HideAllLines();

            // Set every line at its start, enabled
            for (int i = 0; i < lines.Count; i++)
            {
                var setup = lines[i];
                if (setup == null || setup.lineRenderer == null) continue;
                if (setup.startPoint == null || setup.endPoint == null) continue;

                setup.lineRenderer.enabled = true;
                setup.lineRenderer.positionCount = 2;
                setup.lineRenderer.SetPosition(0, setup.startPoint.position);
                setup.lineRenderer.SetPosition(1, setup.startPoint.position);
            }

            float t = 0f;
            while (t < drawDuration)
            {
                t += Time.deltaTime;
                float p = ease.Evaluate(Mathf.Clamp01(t / drawDuration));

                for (int i = 0; i < lines.Count; i++)
                {
                    var setup = lines[i];
                    if (setup == null || setup.lineRenderer == null) continue;
                    if (setup.startPoint == null || setup.endPoint == null) continue;

                    Vector3 pos = Vector3.Lerp(setup.startPoint.position, setup.endPoint.position, p);
                    setup.lineRenderer.SetPosition(1, pos);
                }

                yield return null;
            }

            // Final snap to end
            for (int i = 0; i < lines.Count; i++)
            {
                var setup = lines[i];
                if (setup == null || setup.lineRenderer == null) continue;
                if (setup.startPoint == null || setup.endPoint == null) continue;
                setup.lineRenderer.SetPosition(1, setup.endPoint.position);
            }

            routine = null;
            onComplete?.Invoke();
        }

        public void HideAllLines()
        {
            if (lines == null) return;
            foreach (var setup in lines)
            {
                if (setup != null && setup.lineRenderer != null)
                {
                    setup.lineRenderer.positionCount = 0;
                    setup.lineRenderer.enabled = false;
                }
            }
        }

        public void ShowAllInstantly()
        {
            HideAllLines();
            foreach (var setup in lines)
            {
                if (setup == null || setup.lineRenderer == null) continue;
                if (setup.startPoint == null || setup.endPoint == null) continue;

                setup.lineRenderer.enabled = true;
                setup.lineRenderer.positionCount = 2;
                setup.lineRenderer.SetPosition(0, setup.startPoint.position);
                setup.lineRenderer.SetPosition(1, setup.endPoint.position);
            }
        }

        public void Teardown()
        {
            if (routine != null) { StopCoroutine(routine); routine = null; }
            HideAllLines();
        }
    }
}