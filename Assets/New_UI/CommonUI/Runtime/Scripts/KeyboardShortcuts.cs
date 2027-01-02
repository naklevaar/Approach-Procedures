using UnityEngine;
#if ENABLE_INPUT_SYSTEM && MHC_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MHCockpit.ModuleUI
{
    /// <summary>
    /// Keyboard shortcuts that work alongside touch and mouse: Esc or P pauses / resumes (Esc is also the
    /// Android back button); Esc closes the menu first when it is open. Lives on the UI canvas in the scene;
    /// the pause button shows the paused state, so nothing is drawn by this script.
    /// </summary>
    public class KeyboardShortcuts : MonoBehaviour
    {
        void Update()
        {
            // The guide handles its own keys (Esc skips it)
            if (GuideTour.IsActive || !PausePressed()) return;
            // Esc / back closes the hamburger menu first; otherwise it pauses or resumes
            if (HamburgerMenu.IsOpen) HamburgerMenu.CloseActive();
            else PauseToggle.SetPaused(!PauseToggle.Paused);
        }

        static bool PausePressed()
        {
#if ENABLE_INPUT_SYSTEM && MHC_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
#else
            return false;
#endif
        }
    }
}
