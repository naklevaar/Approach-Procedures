using TMPro;
using UnityEngine;

namespace MHCockpit.ModuleUI
{
    /// <summary>
    /// Per-module wording for the shared UI: the title next to the capsule, the menu heading and the list heading.
    /// Create one per project (Create > MH Cockpit > Module UI Settings) and assign it on the ModuleUI prefab's root.
    /// </summary>
    [CreateAssetMenu(menuName = "MH Cockpit/Module UI Settings", fileName = "ModuleUISettings")]
    public class ModuleUISettings : ScriptableObject
    {
        [Header("Title next to the navigation capsule")]
        public string eyebrow = "COURSE";
        public string title = "MODULE NAME";

        [Header("Menu heading")]
        public string menuTitle = "Course";
        public string menuSubtitle = "MODULE NAME";

        [Header("Menu list")]
        public string listHeading = "LEVELS";

        [Header("Branding")]
        [Tooltip("Company logo shown in the menu heading (fills the logo badge, aspect kept). Empty = the default plane icon.")]
        public Sprite logo;

        [Tooltip("Optional font for every text in the shared UI (empty = keep the prefab's font).")]
        public TMP_FontAsset font;
    }
}
