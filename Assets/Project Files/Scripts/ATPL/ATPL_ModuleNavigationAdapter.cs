using System;
using UnityEngine;
using MHCockpit.ModuleUI;
using ATPL.Core;

namespace ATPL.UI
{
    /// <summary>
    /// Connects the ATPL Training Engine to the shared MH Cockpit Module UI (CommonUI).
    /// Implements IModuleNavigation to drive the NavCapsule (Previous, Next, Step N of 16, Pause)
    /// and the slide-in HamburgerMenu (progress, 16 procedure slides list, restart, skip, sound).
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class ATPL_ModuleNavigationAdapter : MonoBehaviour, IModuleNavigation
    {
        public static ATPL_ModuleNavigationAdapter Instance { get; private set; }

        public event Action Changed;

        [Header("Engine Controller References")]
        [SerializeField] private ATPL_MasterController masterController;

        private readonly string[] slideTitles = new string[]
        {
            "01. Introduction & Problem Framing",
            "02. Straight-In vs NPA Minima",
            "03. Aircraft Speed Categories",
            "04. Minimum Sector Altitude (MSA)",
            "05. ILS Glideslope & Failure",
            "06. Precision Approach Categories",
            "07. Circling Approaches",
            "08. Approach Ban Rules",
            "09. Primary vs Secondary Areas",
            "10. Standard Terminal Arrival (STAR)",
            "11. 5 Instrument Approach Segments",
            "12. System Minima Calculations",
            "13. Track Reversals & Base Turns",
            "14. Missed Approach Segments",
            "15. Published Information & RNAV / PBN"
        };

        private void Awake()
        {
            Instance = this;
            if (masterController == null)
            {
                masterController = FindFirstObjectByType<ATPL_MasterController>();
            }
        }

        private void Start()
        {
            if (masterController == null)
            {
                masterController = FindFirstObjectByType<ATPL_MasterController>();
            }

            if (masterController != null)
            {
                masterController.OnSceneChanged += RaiseChanged;
                masterController.OnSlideRequirementStateChanged += RaiseChanged;
            }

            RaiseChanged();
        }

        private void OnDestroy()
        {
            if (masterController != null)
            {
                masterController.OnSceneChanged -= RaiseChanged;
                masterController.OnSlideRequirementStateChanged -= RaiseChanged;
            }
            if (Instance == this) Instance = null;
        }

        public void RaiseChanged()
        {
            Changed?.Invoke();
        }

        // ---------- Steps (Navigation Capsule) ----------
        public int StepCount => masterController != null ? masterController.TotalScenes : 15;
        public int CurrentStep => masterController != null ? masterController.CurrentSceneIndex : 0;
        public bool IsStepCompleted(int step) => masterController != null && masterController.IsSceneCompleted(step);

        public bool CanGoPrevious => CurrentStep > 0;
        public bool CanGoNext => masterController != null && (!masterController.IsClosingPanelActive);
        public bool HasNextStep => masterController != null && (!masterController.IsClosingPanelActive);

        public void GoPrevious()
        {
            if (masterController != null && CanGoPrevious)
            {
                masterController.PrevSlide();
                RaiseChanged();
            }
        }

        public void GoNext()
        {
            if (masterController != null && HasNextStep)
            {
                masterController.NextSlide();
                RaiseChanged();
            }
        }

        // ---------- Menu Actions ----------
        public void SkipStep()
        {
            GoNext();
        }

        public void RestartStep()
        {
            if (masterController != null)
            {
                masterController.ReloadCurrentScene();
                RaiseChanged();
            }
        }

        public void RestartModule()
        {
            if (ATPL_UIManager.Instance != null)
            {
                ATPL_UIManager.Instance.RestartModule();
            }
            else if (masterController != null)
            {
                masterController.ResetCourse();
                RaiseChanged();
            }
        }

        // ---------- Menu List (16 Procedure Slides) ----------
        public int EntryCount => StepCount;

        public string EntryName(int entry)
        {
            if (entry >= 0 && entry < slideTitles.Length)
                return slideTitles[entry];
            return $"Slide {entry + 1:D2}";
        }

        public bool IsEntryCompleted(int entry) => IsStepCompleted(entry);
        public bool IsEntryCurrent(int entry) => entry == CurrentStep;

        public void SelectEntry(int entry)
        {
            if (masterController != null && entry >= 0 && entry < StepCount)
            {
                masterController.JumpToSlide(entry);
                RaiseChanged();
            }
        }
    }
}

