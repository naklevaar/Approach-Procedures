using UnityEngine;
using UnityEngine.UI;

namespace MHCockpit.ModuleUI
{
    /// <summary>
    /// Top-left Pause button: freezes the whole simulation (aircraft, weather, wind, particles and sound) by setting
    /// Time.timeScale to 0 and pausing the audio listener. The UI keeps working because it runs on unscaled time.
    /// The icon swaps between pause and play.
    /// </summary>
    public class PauseToggle : MonoBehaviour
    {
        public Button button;
        public Image icon;
        public Sprite pauseSprite;
        public Sprite playSprite;

        public static bool Paused { get; private set; }
        /// <summary>True when a pause button exists in the interface (it shows the paused state itself).</summary>
        public static bool HasButton => instance != null;

        static PauseToggle instance;

        void Start()
        {
            instance = this;
            if (button != null) button.onClick.AddListener(Toggle);
            Apply(false);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (Paused) SetPaused(false);
        }

        public void Toggle() => Apply(!Paused);

        /// <summary>Pause or resume from anywhere (keyboard, back button), with or without a pause button.</summary>
        public static void SetPaused(bool paused)
        {
            if (instance != null) instance.Apply(paused);
            else ApplyState(paused);
        }

        static void ApplyState(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
        }

        public void Apply(bool paused)
        {
            ApplyState(paused);
            if (icon != null)
            {
                var s = paused ? playSprite : pauseSprite;
                if (s != null) icon.sprite = s;
            }
        }
    }
}
