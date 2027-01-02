using System;
using TMPro;
using UnityEngine;

namespace MHCockpit.ModuleUI
{
    /// <summary>
    /// Root of the ModuleUI prefab: finds the module's IModuleNavigation adapter, forwards its Changed event to the
    /// capsule and drawer, and writes the module's wording (ModuleUISettings) into the shared texts.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ModuleUIRoot : MonoBehaviour
    {
        [Tooltip("The module's adapter (a MonoBehaviour implementing IModuleNavigation). Empty = found in the scene.")]
        public MonoBehaviour navigationSource;
        public ModuleUISettings settings;

        [Header("Texts filled from the settings")]
        public TMP_Text eyebrow;
        public TMP_Text title;
        public TMP_Text menuTitle;
        public TMP_Text menuSubtitle;
        public TMP_Text listHeading;
        [Tooltip("Logo image in the menu heading; gets the settings' logo when one is set.")]
        public UnityEngine.UI.Image menuLogo;

        /// <summary>Raised whenever the module reports a change.</summary>
        public event Action Changed;

        public IModuleNavigation Navigation { get; private set; }

        void Awake()
        {
            Navigation = navigationSource as IModuleNavigation;
            if (Navigation == null)
            {
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (mb is IModuleNavigation nav) { Navigation = nav; navigationSource = mb; break; }
            }
            if (Navigation == null) Debug.LogWarning("[ModuleUI] No IModuleNavigation adapter found; navigation and menu actions are disabled.", this);
            else Navigation.Changed += RaiseChanged;
            ApplySettings();
        }

        void OnDestroy()
        {
            if (Navigation != null) Navigation.Changed -= RaiseChanged;
        }

        void RaiseChanged() => Changed?.Invoke();

        /// <summary>Writes the settings' wording (and optional font) into the shared UI.</summary>
        public void ApplySettings()
        {
            if (settings == null) return;
            Set(eyebrow, settings.eyebrow);
            Set(title, settings.title);
            Set(menuTitle, settings.menuTitle);
            Set(menuSubtitle, settings.menuSubtitle);
            Set(listHeading, settings.listHeading);
            if (menuLogo != null && settings.logo != null)
            {
                menuLogo.sprite = settings.logo;
                menuLogo.preserveAspect = true;
            }
            if (settings.font != null)
                foreach (var t in GetComponentsInChildren<TMP_Text>(true)) t.font = settings.font;
        }

        static void Set(TMP_Text t, string value)
        {
            if (t != null && value != null) t.text = value;
        }
    }
}
