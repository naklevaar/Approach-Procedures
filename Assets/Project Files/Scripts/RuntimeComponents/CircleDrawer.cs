using System;
using System.Collections;
using UnityEngine;

namespace TutorialFramework.RuntimeComponents
{
    /// Draws a circle with a LineRenderer, progressively.
    /// If 'tip' is assigned, the circle STARTS at the tip, leaves in the tip's forward
    /// direction, curls around and closes back at the tip.
    /// If 'tip' is empty, it falls back to a circle centered on this object.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    public class CircleDrawer : MonoBehaviour
    {
        [Header("Shape")]
        public float radius = 5f;
        [Range(12, 200)]
        public int segments = 64;

        [Tooltip("Axis the circle is drawn around (world space). (0,1,0) = flat circle seen from above.")]
        public Vector3 axis = Vector3.up;

        [Header("Start From Arrow Tip")]
        [Tooltip("Empty transform placed exactly at the arrow tip. Leave empty to center the circle on this object.")]
        public Transform tip;

        [Tooltip("Direction the arrow points, in the tip's LOCAL space. Default = tip's blue (forward) axis.")]
        public Vector3 tipForwardLocal = Vector3.forward;

        [Tooltip("True = curls to the right of the arrow direction, false = to the left (seen along the axis).")]
        public bool clockwise = true;

        [Header("Draw")]
        public float drawDuration = 2f;

        [Header("Events")]
        public Action OnDrawComplete;

        private LineRenderer line;
        private Coroutine routine;

        // Basis computed when a draw starts: pos(a) = center + radius * (radial * cos a + tangent * sin a)
        private Vector3 center;
        private Vector3 radial;
        private Vector3 tangent;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 0;
            line.enabled = false;
        }

        public void Draw(Action onComplete = null)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(DrawRoutine(onComplete));
        }

        public void Clear()
        {
            if (routine != null) { StopCoroutine(routine); routine = null; }
            if (line != null) { line.positionCount = 0; line.enabled = false; }
        }

        public void ShowInstant()
        {
            Clear();
            if (line == null) return;

            ComputeBasis(out center, out radial, out tangent);

            line.enabled = true;
            line.loop = false;
            line.positionCount = segments + 1;
            for (int i = 0; i <= segments; i++)
                line.SetPosition(i, PointAt(i));
        }

        private IEnumerator DrawRoutine(Action onComplete)
        {
            // Computed once, at the moment drawing begins.
            ComputeBasis(out center, out radial, out tangent);

            line.enabled = true;
            line.loop = false;
            line.positionCount = 0;

            float duration = Mathf.Max(0.01f, drawDuration);
            float t = 0f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);
                int visible = Mathf.Clamp(Mathf.CeilToInt(p * segments) + 1, 2, segments + 1);

                line.positionCount = visible;
                for (int i = 0; i < visible; i++)
                    line.SetPosition(i, PointAt(i));

                yield return null;
            }

            // Ensure a complete, closed circle at the end
            line.positionCount = segments + 1;
            for (int i = 0; i <= segments; i++)
                line.SetPosition(i, PointAt(i));

            routine = null;
            OnDrawComplete?.Invoke();
            onComplete?.Invoke();
        }

        private Vector3 PointAt(int i)
        {
            float a = (float)i / segments * Mathf.PI * 2f;
            return center + radius * (radial * Mathf.Cos(a) + tangent * Mathf.Sin(a));
        }

        private void ComputeBasis(out Vector3 c, out Vector3 r0, out Vector3 tan)
        {
            Vector3 n = axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.up;

            if (tip == null)
            {
                // Fallback: circle centered on this object (original behavior).
                Quaternion rot = Quaternion.FromToRotation(Vector3.forward, n);
                c = transform.position;
                r0 = rot * Vector3.right;
                tan = rot * Vector3.up;
                return;
            }

            // Arrow direction projected onto the circle's plane.
            Vector3 fwd = tip.TransformDirection(tipForwardLocal);
            Vector3 t = Vector3.ProjectOnPlane(fwd, n);
            if (t.sqrMagnitude < 0.0001f)
                t = Vector3.Cross(n, Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.forward);
            t.Normalize();

            // Center sits to one side of the tip, perpendicular to the arrow direction.
            Vector3 side = Vector3.Cross(n, t) * (clockwise ? 1f : -1f);

            c = tip.position + side * radius;
            r0 = -side;      // from center back to the tip -> first point is exactly the tip
            tan = t;         // leaves the tip along the arrow direction
        }

        private void OnDrawGizmosSelected()
        {
            if (segments < 3) return;

            Vector3 c, r0, tan;
            ComputeBasis(out c, out r0, out tan);

            Gizmos.color = Color.yellow;
            Vector3 prev = c + radius * r0;
            for (int i = 1; i <= segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                Vector3 next = c + radius * (r0 * Mathf.Cos(a) + tan * Mathf.Sin(a));
                Gizmos.DrawLine(prev, next);
                prev = next;
            }

            Gizmos.color = Color.green;
            Gizmos.DrawSphere(c + radius * r0, radius * 0.04f);
        }
    }
}