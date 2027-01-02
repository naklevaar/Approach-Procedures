using System;
using System.Collections;
using UnityEngine;

namespace TutorialFramework.RuntimeComponents
{
    /// Draws three lines in sequence:
    ///   VOR1 -> waypoint   (dotted)   — plays alongside VOR2
    ///   VOR2 -> waypoint   (dotted)   — plays alongside VOR1
    ///   aircraft -> waypoint -> runway  (solid) — plays after a short hold
    /// Lives on any GameObject; the caller configures markers + LineRenderers.
    [DisallowMultipleComponent]
    public class MultiLineSequenceDrawer : MonoBehaviour
    {
        [Header("Line Renderers (set at runtime)")]
        public LineRenderer vorLine1;
        public LineRenderer vorLine2;
        public LineRenderer pathLine;

        [Header("Markers (set at runtime)")]
        public Transform vorAnchor1;
        public Transform vorAnchor2;
        public Transform waypointAnchor;
        public Transform aircraftAnchor;
        public Transform runwayAnchor;

        [Header("Timing")]
        public float vorLineDrawDuration = 1.2f;
        public float holdAfterVorLines = 0.3f;
        public float pathLegOneDuration = 1.0f;
        public float pathLegTwoDuration = 1.0f;

        [Header("Events")]
        public Action OnSequenceComplete;

        private Coroutine routine;

        private void Awake()
        {
            HideAllLines();
        }

        public void Configure(
            Transform vor1,
            Transform vor2,
            Transform waypoint,
            Transform aircraft,
            Transform runway,
            LineRenderer vor1LR,
            LineRenderer vor2LR,
            LineRenderer pathLR)
        {
            vorAnchor1 = vor1;
            vorAnchor2 = vor2;
            waypointAnchor = waypoint;
            aircraftAnchor = aircraft;
            runwayAnchor = runway;
            vorLine1 = vor1LR;
            vorLine2 = vor2LR;
            pathLine = pathLR;
        }

        public void Play(Action onComplete = null)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(SequenceRoutine(onComplete));
        }

        private IEnumerator SequenceRoutine(Action onComplete)
        {
            HideAllLines();

            if (vorAnchor1 == null || vorAnchor2 == null || waypointAnchor == null ||
                aircraftAnchor == null || runwayAnchor == null)
            {
                Debug.LogError("[MultiLineSequenceDrawer] Missing one or more anchors.");
                onComplete?.Invoke();
                yield break;
            }

            Vector3 pVor1 = vorAnchor1.position;
            Vector3 pVor2 = vorAnchor2.position;
            Vector3 pWp = waypointAnchor.position;
            Vector3 pAc = aircraftAnchor.position;
            Vector3 pRwy = runwayAnchor.position;

            // ---- VOR dotted lines — draw in parallel ----
            if (vorLine1 != null)
            {
                vorLine1.positionCount = 2;
                vorLine1.SetPosition(0, pVor1);
                vorLine1.SetPosition(1, pVor1);
                vorLine1.enabled = true;
            }
            if (vorLine2 != null)
            {
                vorLine2.positionCount = 2;
                vorLine2.SetPosition(0, pVor2);
                vorLine2.SetPosition(1, pVor2);
                vorLine2.enabled = true;
            }

            float t = 0f;
            while (t < vorLineDrawDuration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / vorLineDrawDuration);

                if (vorLine1 != null)
                    vorLine1.SetPosition(1, Vector3.Lerp(pVor1, pWp, p));
                if (vorLine2 != null)
                    vorLine2.SetPosition(1, Vector3.Lerp(pVor2, pWp, p));

                yield return null;
            }

            if (vorLine1 != null) vorLine1.SetPosition(1, pWp);
            if (vorLine2 != null) vorLine2.SetPosition(1, pWp);

            if (holdAfterVorLines > 0f)
                yield return new WaitForSeconds(holdAfterVorLines);

            // ---- Solid path: aircraft -> waypoint -> runway ----
            if (pathLine != null)
            {
                pathLine.positionCount = 3;
                pathLine.SetPosition(0, pAc);
                pathLine.SetPosition(1, pAc);   // will animate to waypoint
                pathLine.SetPosition(2, pAc);   // will animate to runway
                pathLine.enabled = true;
            }

            // Leg 1: aircraft -> waypoint
            t = 0f;
            while (t < pathLegOneDuration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / pathLegOneDuration);
                if (pathLine != null)
                    pathLine.SetPosition(1, Vector3.Lerp(pAc, pWp, p));
                yield return null;
            }
            if (pathLine != null) pathLine.SetPosition(1, pWp);

            // Leg 2: waypoint -> runway
            t = 0f;
            while (t < pathLegTwoDuration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / pathLegTwoDuration);
                if (pathLine != null)
                    pathLine.SetPosition(2, Vector3.Lerp(pWp, pRwy, p));
                yield return null;
            }
            if (pathLine != null) pathLine.SetPosition(2, pRwy);

            routine = null;
            OnSequenceComplete?.Invoke();
            onComplete?.Invoke();
        }

        private void HideAllLines()
        {
            if (vorLine1 != null) { vorLine1.positionCount = 0; vorLine1.enabled = false; }
            if (vorLine2 != null) { vorLine2.positionCount = 0; vorLine2.enabled = false; }
            if (pathLine != null) { pathLine.positionCount = 0; pathLine.enabled = false; }
        }

        public void Teardown()
        {
            if (routine != null) { StopCoroutine(routine); routine = null; }
            HideAllLines();
        }
    }
}