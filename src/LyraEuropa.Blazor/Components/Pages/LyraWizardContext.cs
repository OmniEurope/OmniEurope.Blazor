namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What an <see cref="LyraWizard"/> shares with its steps: the steps in declaration order, and which
/// one is current. A step registers itself when it is initialized and leaves when it is disposed.
/// </summary>
internal sealed class LyraWizardContext(Action changed)
{
    private readonly List<ILyraWizardStepView> _steps = [];

    internal IReadOnlyList<ILyraWizardStepView> Steps => _steps;

    internal int CurrentIndex { get; set; }

    internal bool IsCurrent(ILyraWizardStepView step) => _steps.IndexOf(step) == CurrentIndex;

    internal void Register(ILyraWizardStepView step)
    {
        _steps.Add(step);
        changed();
    }

    internal void Unregister(ILyraWizardStepView step)
    {
        if (_steps.Remove(step))
        {
            changed();
        }
    }

    /// <summary>A step's title or gate changed: the wizard redraws its step list and its buttons.</summary>
    internal void StepChanged() => changed();
}
