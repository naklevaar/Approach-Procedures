using System;

namespace MHCockpit.ModuleUI
{
    /// <summary>
    /// What the shared module UI needs from a module. Each module implements this once (an adapter on any GameObject)
    /// and the navigation capsule, menu drawer and guide work with it; the shared UI never knows the module itself.
    /// Steps drive the capsule (Step N of M, Previous / Next); entries fill the menu's list (they can be the steps,
    /// topics, types... whatever the module wants to list).
    /// </summary>
    public interface IModuleNavigation
    {
        /// <summary>Raise after anything above changes (step, completion, what Next allows...).</summary>
        event Action Changed;

        int StepCount { get; }
        int CurrentStep { get; }
        bool IsStepCompleted(int step);

        bool CanGoPrevious { get; }
        /// <summary>Next is shown but dimmed while false (e.g. until the step is completed).</summary>
        bool CanGoNext { get; }
        /// <summary>False on the last step: Next is hidden.</summary>
        bool HasNextStep { get; }
        void GoPrevious();
        void GoNext();

        /// <summary>Menu: move on without completing the current step.</summary>
        void SkipStep();
        /// <summary>Menu: start the current step again from its defaults.</summary>
        void RestartStep();
        /// <summary>Menu: start the whole module again from the first step.</summary>
        void RestartModule();

        int EntryCount { get; }
        string EntryName(int entry);
        /// <summary>Shown as a tick on the entry's number and a lit progress segment.</summary>
        bool IsEntryCompleted(int entry);
        /// <summary>Shown highlighted with a "THIS STEP" tag.</summary>
        bool IsEntryCurrent(int entry);
        /// <summary>Menu: the player tapped this entry (the menu closes afterwards).</summary>
        void SelectEntry(int entry);
    }

    /// <summary>Optional interface for module-level navigation in the top-left capsule.</summary>
    public interface IModuleSectionNavigation
    {
        int ModuleCount { get; }
        int CurrentModuleIndex { get; }
        bool CanGoPreviousModule { get; }
        bool CanGoNextModule { get; }
        void PreviousModule();
        void NextModule();
    }
}
