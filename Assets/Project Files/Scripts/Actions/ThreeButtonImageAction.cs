using System;
using System.Collections.Generic;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;
using UnityEngine;
using UnityEngine.UI;

namespace TutorialFramework.Actions
{
    [Serializable]
    public class ButtonImageEntry
    {
        [Tooltip("TutorialObject ID of the button.")]
        public string buttonId;

        [Tooltip("TutorialObject ID of the UI image to show when this button is clicked.")]
        public string imageId;

        [Tooltip("Optional: other GameObjects to enable when this button is clicked. " +
                 "Hides nothing by default — use this for e.g. a caption panel that goes with the image.")]
        public List<string> extraObjectsToEnable = new List<string>();

        [Tooltip("Optional: other GameObjects to disable when this button is clicked.")]
        public List<string> extraObjectsToDisable = new List<string>();
    }

    /// Three (or N) buttons, replace-mode image display.
    /// Clicking a button shows only its image (hides all others) and toggles extras.
    /// Buttons stay clickable. Action completes when all buttons have been clicked at least once.
    [Serializable]
    public class ThreeButtonImageAction : TutorialAction
    {
        [Header("Entries (order matches button order in scene, if relevant)")]
        public List<ButtonImageEntry> entries = new List<ButtonImageEntry>();

        [Header("Instruction")]
        [TextArea(1, 3)]
        public string instructionText = "Click each button to view its image.";

        [Header("Success Toggles")]
        public List<string> objectsToEnableOnSuccess = new List<string>();
        public List<string> objectsToDisableOnSuccess = new List<string>();

        // runtime
        private Action onCompleteCallback;
        private readonly List<GameObject> imageObjects = new List<GameObject>();
        private readonly List<GameObject[]> extraEnableObjects = new List<GameObject[]>();
        private readonly List<GameObject[]> extraDisableObjects = new List<GameObject[]>();
        private readonly List<Button> buttons = new List<Button>();
        private readonly HashSet<int> clickedEntries = new HashSet<int>();

        public override void Execute(TutorialContext context, Action onComplete)
        {
            onCompleteCallback = onComplete;
            clickedEntries.Clear();
            imageObjects.Clear();
            extraEnableObjects.Clear();
            extraDisableObjects.Clear();
            buttons.Clear();

            if (!string.IsNullOrEmpty(instructionText) && context.UI != null)
                context.UI.SetActionInstruction(instructionText, ActionInstructionType.Touch);

            // Resolve + hide all images at start
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];

                // Image
                var imgTut = TutorialObjectRegistry.Get(e.imageId);
                GameObject img = imgTut != null ? imgTut.gameObject : null;
                if (img != null) img.SetActive(false);
                imageObjects.Add(img);

                // Extra enable
                var enableList = new GameObject[e.extraObjectsToEnable.Count];
                for (int j = 0; j < e.extraObjectsToEnable.Count; j++)
                {
                    var t = TutorialObjectRegistry.Get(e.extraObjectsToEnable[j]);
                    enableList[j] = t != null ? t.gameObject : null;
                    if (enableList[j] != null) enableList[j].SetActive(false);
                }
                extraEnableObjects.Add(enableList);

                // Extra disable
                var disableList = new GameObject[e.extraObjectsToDisable.Count];
                for (int j = 0; j < e.extraObjectsToDisable.Count; j++)
                {
                    var t = TutorialObjectRegistry.Get(e.extraObjectsToDisable[j]);
                    disableList[j] = t != null ? t.gameObject : null;
                }
                extraDisableObjects.Add(disableList);

                // Button
                var btnTut = TutorialObjectRegistry.Get(e.buttonId);
                Button btn = btnTut != null ? btnTut.GetComponent<Button>() : null;
                buttons.Add(btn);

                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.interactable = true;
                    int captured = i;
                    btn.onClick.AddListener(() => HandleButtonClicked(captured));
                }
                else
                {
                    Debug.LogWarning($"[ThreeButtonImageAction] Button '{e.buttonId}' not found or has no Button component.");
                }
            }
        }

        private void HandleButtonClicked(int index)
        {
            if (index < 0 || index >= entries.Count) return;

            // Hide all images
            for (int i = 0; i < imageObjects.Count; i++)
            {
                if (imageObjects[i] != null && i != index)
                    imageObjects[i].SetActive(false);
            }

            // Hide all extra-enables except this entry's
            for (int i = 0; i < extraEnableObjects.Count; i++)
            {
                if (i == index) continue;
                foreach (var go in extraEnableObjects[i])
                    if (go != null) go.SetActive(false);
            }

            // Show this entry's image
            if (imageObjects[index] != null)
                imageObjects[index].SetActive(true);

            // Enable this entry's extras
            foreach (var go in extraEnableObjects[index])
                if (go != null) go.SetActive(true);

            // Disable this entry's extras-to-disable
            foreach (var go in extraDisableObjects[index])
                if (go != null) go.SetActive(false);

            // Count this as clicked
            clickedEntries.Add(index);

            if (clickedEntries.Count >= entries.Count)
                FinishSuccess();
        }

        private void FinishSuccess()
        {
            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);

            var cb = onCompleteCallback;
            onCompleteCallback = null;
            cb?.Invoke();
        }

        private void ToggleObjects(List<string> ids, bool active)
        {
            if (ids == null) return;
            foreach (var id in ids)
            {
                if (string.IsNullOrWhiteSpace(id)) continue;
                var o = TutorialObjectRegistry.Get(id);
                if (o != null) o.gameObject.SetActive(active);
            }
        }

        public override void ResetAction(TutorialContext context)
        {
            foreach (var img in imageObjects)
                if (img != null) img.SetActive(false);

            foreach (var arr in extraEnableObjects)
                foreach (var go in arr)
                    if (go != null) go.SetActive(false);

            foreach (var btn in buttons)
            {
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.interactable = true;
                }
            }

            imageObjects.Clear();
            extraEnableObjects.Clear();
            extraDisableObjects.Clear();
            buttons.Clear();
            clickedEntries.Clear();
            onCompleteCallback = null;
        }

        public override void FastForward(TutorialContext context)
        {
            // Show all images as if all buttons had been clicked
            foreach (var img in imageObjects)
                if (img != null) img.SetActive(true);

            foreach (var arr in extraEnableObjects)
                foreach (var go in arr)
                    if (go != null) go.SetActive(true);

            clickedEntries.Clear();
            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);
        }
    }
}