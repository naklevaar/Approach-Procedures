using System;
using System.Collections;
using UnityEngine;

namespace TutorialFramework.RuntimeComponents
{
    /// Draws a LineRenderer progressively from start to end over a duration.
    /// Lives on the LineRenderer GameObject.
    [RequireComponent(typeof(LineRenderer))]
    public class RVRLineDrawer : MonoBehaviour
    {
        [Header("Positions (set by action at runtime)")]
        public Transform startPoint;
        public Transform endPoint;

        [Header("Draw Settings")]
        public float drawDuration = 1.5f;
        public AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("Events")]
        public Action OnDrawComplete;
        public Action<float> OnDrawProgress;

        private LineRenderer line;
        private Coroutine routine;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.positionCount = 0;
            line.enabled = false;
        }

        public void Configure(Transform start, Transform end)
        {
            startPoint = start;
            endPoint = end;
        }

        public void Draw(Action onComplete = null)
        {
            if (startPoint == null || endPoint == null)
            {
                Debug.LogError("[RVRLineDrawer] Start or End point not assigned.");
                onComplete?.Invoke();
                return;
            }

            if (routine != null) StopCoroutine(routine);
            line.enabled = true;
            routine = StartCoroutine(DrawRoutine(onComplete));
        }

        private IEnumerator DrawRoutine(Action onComplete)
        {
            Vector3 start = startPoint.position;
            Vector3 end = endPoint.position;

            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, start);

            float t = 0f;
            while (t < drawDuration)
            {
                t += Time.deltaTime;
                float p = ease.Evaluate(Mathf.Clamp01(t / drawDuration));
                line.SetPosition(1, Vector3.Lerp(start, end, p));
                OnDrawProgress?.Invoke(p);
                yield return null;
            }

            line.SetPosition(1, end);
            OnDrawProgress?.Invoke(1f);
            routine = null;

            OnDrawComplete?.Invoke();
            onComplete?.Invoke();
        }

        public void Clear()
        {
            if (routine != null) { StopCoroutine(routine); routine = null; }
            OnDrawProgress = null;
            if (line != null)
            {
                line.positionCount = 0;
                line.enabled = false;
            }
        }

        public void ShowInstant()
        {
            Clear();
            if (line != null && startPoint != null && endPoint != null)
            {
                line.positionCount = 2;
                line.SetPosition(0, startPoint.position);
                line.SetPosition(1, endPoint.position);
                line.enabled = true;
            }
        }
    }
}