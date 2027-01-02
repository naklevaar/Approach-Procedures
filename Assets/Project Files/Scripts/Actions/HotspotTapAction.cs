using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    /// Scene 07 mechanic (3D, discovery-based):
    /// Tap a reference -> its panel shows for N seconds -> panel hides
    /// -> hotspot disables -> ✓ reward appears -> short cooldown
    /// -> next tap allowed. Action completes when all hotspots found.
    [Serializable]
    public class HotspotPanelAction : TutorialAction
    {
        [Serializable]
        public class HotspotEntry
        {
            [Tooltip("TutorialObject ID of the world-space hotspot (with collider).")]
            public string hotspotId;

            [Tooltip("TutorialObject ID of the UI panel shown when this hotspot is tapped.")]
            public string panelId;

            [Tooltip("Optional: ✓ sprite shown at the hotspot after the panel closes.")]
            public string rewardId;
        }

        [Header("Hotspots (in any order)")]
        public List<HotspotEntry> hotspots = new List<HotspotEntry>();

        [Header("Timing")]
        [Tooltip("Seconds each panel stays visible before auto-hiding.")]
        public float panelDuration = 3f;

        [Tooltip("Seconds to wait after a panel closes before the next tap is accepted.")]
        public float cooldownAfterPanel = 0.35f;

        [Header("Progress (optional)")]
        [Tooltip("TMP text showing 'X / N found'. Leave blank to skip.")]
        public string progressTextId;
        public string progressFormat = "{0} / {1} found";

        [Header("Instruction")]
        [TextArea(1, 3)]
        public string instructionText = "Tap each visual reference on the runway.";

        [Header("Success Toggles")]
        public List<string> objectsToEnableOnSuccess = new List<string>();
        public List<string> objectsToDisableOnSuccess = new List<string>();

        // runtime
        private Action onCompleteCallback;
        private MonoBehaviour coroutineRunner;
        private int foundCount;
        private bool tapLocked;
        private readonly List<HotspotTappable> activeHotspots = new List<HotspotTappable>();
        private readonly List<GameObject> panelObjects = new List<GameObject>();
        private readonly List<GameObject> rewardObjects = new List<GameObject>();
        private Coroutine activeSequence;

        public override void Execute(TutorialContext context, Action onComplete)
        {
            onCompleteCallback = onComplete;
            coroutineRunner = context != null ? context.CoroutineRunner : null;
            foundCount = 0;
            tapLocked = false;

            if (!string.IsNullOrEmpty(instructionText) && context.UI != null)
                context.UI.SetActionInstruction(instructionText, ActionInstructionType.Touch);

            // Hide all panels and rewards at start, resolve them
            panelObjects.Clear();
            rewardObjects.Clear();
            activeHotspots.Clear();

            for (int i = 0; i < hotspots.Count; i++)
            {
                var h = hotspots[i];

                var panelTut = TutorialObjectRegistry.Get(h.panelId);
                GameObject panel = panelTut != null ? panelTut.gameObject : null;
                panelObjects.Add(panel);
                if (panel != null) panel.SetActive(false);

                var rewardTut = TutorialObjectRegistry.Get(h.rewardId);
                GameObject reward = rewardTut != null ? rewardTut.gameObject : null;
                rewardObjects.Add(reward);
                if (reward != null) reward.SetActive(false);
            }

            // Wire hotspots — all enabled, tappable
            for (int i = 0; i < hotspots.Count; i++)
            {
                var h = hotspots[i];

                var hotspotTut = TutorialObjectRegistry.Get(h.hotspotId);
                if (hotspotTut == null)
                {
                    Debug.LogError($"[HotspotPanelAction] Hotspot '{h.hotspotId}' not found.");
                    activeHotspots.Add(null);
                    continue;
                }

                var hotspot = hotspotTut.GetComponent<HotspotTappable>();
                if (hotspot == null) hotspot = hotspotTut.gameObject.AddComponent<HotspotTappable>();

                int capturedIndex = i;
                hotspot.Enable(() => HandleHotspotTapped(capturedIndex));
                activeHotspots.Add(hotspot);
            }

            UpdateProgressText();
        }

        private void HandleHotspotTapped(int index)
        {
            if (tapLocked) return;
            if (index < 0 || index >= hotspots.Count) return;

            // Check if this hotspot is already found (rewards disabled hotspottable, but double check)
            var reward = rewardObjects[index];
            if (reward != null && reward.activeSelf) return;

            // Disable this hotspot immediately so it can't re-fire
            var hs = activeHotspots[index];
            if (hs != null) hs.Disable();

            tapLocked = true;

            if (coroutineRunner != null)
            {
                if (activeSequence != null) coroutineRunner.StopCoroutine(activeSequence);
                activeSequence = coroutineRunner.StartCoroutine(ShowPanelRoutine(index));
            }
        }

        private IEnumerator ShowPanelRoutine(int index)
        {
            var panel = panelObjects[index];

            // Show panel
            if (panel != null) panel.SetActive(true);

            // Wait for the panel duration
            if (panelDuration > 0f)
                yield return new WaitForSeconds(panelDuration);

            // Hide panel
            if (panel != null) panel.SetActive(false);

            // Show reward ✓
            var reward = rewardObjects[index];
            if (reward != null) reward.SetActive(true);

            foundCount++;
            UpdateProgressText();

            // Cooldown before the next tap
            if (cooldownAfterPanel > 0f)
                yield return new WaitForSeconds(cooldownAfterPanel);

            tapLocked = false;

            // All done?
            if (foundCount >= hotspots.Count)
            {
                FinishSuccess();
            }

            activeSequence = null;
        }

        private void UpdateProgressText()
        {
            if (string.IsNullOrEmpty(progressTextId)) return;

            var t = TutorialObjectRegistry.Get(progressTextId);
            if (t == null) return;

            var tmp = t.GetComponent<TMPro.TMP_Text>();
            if (tmp != null)
                tmp.text = string.Format(progressFormat, foundCount, hotspots.Count);
        }

        private void FinishSuccess()
        {
            foreach (var h in activeHotspots)
                if (h != null) h.Disable();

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
            if (activeSequence != null && coroutineRunner != null)
            {
                coroutineRunner.StopCoroutine(activeSequence);
                activeSequence = null;
            }

            foreach (var h in activeHotspots)
                if (h != null) h.Disable();
            activeHotspots.Clear();

            foreach (var p in panelObjects)
                if (p != null) p.SetActive(false);
            panelObjects.Clear();

            foreach (var r in rewardObjects)
                if (r != null) r.SetActive(false);
            rewardObjects.Clear();

            foundCount = 0;
            tapLocked = false;
            onCompleteCallback = null;
        }

        public override void FastForward(TutorialContext context)
        {
            ResetAction(context);

            // Skip straight to "all found"
            // Re-hide nothing, reveal every reward, mark all found
            // Note: rewardObjects cleared in ResetAction — re-resolve.
            foreach (var h in hotspots)
            {
                var rewardTut = TutorialObjectRegistry.Get(h.rewardId);
                if (rewardTut != null) rewardTut.gameObject.SetActive(true);
            }

            foundCount = hotspots.Count;
            UpdateProgressText();

            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);
        }
    }
}