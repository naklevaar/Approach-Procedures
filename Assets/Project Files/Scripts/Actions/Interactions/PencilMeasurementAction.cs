using System;
using UnityEngine;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    [Serializable]
    public class PencilMeasurementAction : TutorialAction
    {
        [Tooltip("Object ID of the Drawing Surface.")]
        public string surfaceObjectId;

        [Tooltip("Expected length of the line drawn.")]
        public float expectedLength = 10f;

        [Tooltip("Allowed measurement tolerance.")]
        public float allowedTolerance = 0.5f;

        [Tooltip("Optional instruction text override.")]
        public string instructionText = "Draw a straight line to measure the apparatus.";

        public override void Execute(TutorialContext context, Action onComplete)
        {
            if (!string.IsNullOrEmpty(instructionText))
            {
                context.UI.SetInstruction(instructionText);
            }

            var surface = TutorialObjectRegistry.GetComponent<PencilMeasurementSurface>(surfaceObjectId);
            if (surface == null)
            {
                Debug.LogError($"[PencilMeasurementAction] Surface '{surfaceObjectId}' not found or missing PencilMeasurementSurface component!");
                onComplete?.Invoke();
                return;
            }

            surface.BeginDrawing(expectedLength, allowedTolerance, onComplete);
        }

        public override void ResetAction(TutorialContext context)
        {
            var surface = TutorialObjectRegistry.GetComponent<PencilMeasurementSurface>(surfaceObjectId);
            if (surface != null)
            {
                surface.ClearDrawing();
            }
        }
    }
}
