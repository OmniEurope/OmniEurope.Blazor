using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Actions;

/// <summary>A split button whose variant, size, states and main text are parameters.</summary>
public partial class SplitButtonExample : IDisposable
{
    private readonly SimulatedWork _work = new();

    /// <summary>What the button means; both halves take the colour of the variant.</summary>
    [Parameter]
    public LyraButtonVariant Variant { get; set; } = LyraButtonVariant.Secondary;

    /// <summary>The size of both halves.</summary>
    [Parameter]
    public LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    /// <summary>Whether both halves stop reacting.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Whether the button is busy, set by hand.</summary>
    [Parameter]
    public bool Busy { get; set; }

    /// <summary>Whether the main action simulates two seconds of work.</summary>
    [Parameter]
    public bool BusyOnClick { get; set; } = true;

    /// <summary>Whether the last entry of the menu, the deletion, is unavailable.</summary>
    [Parameter]
    public bool DeleteDisabled { get; set; } = true;

    /// <summary>The text of the main half.</summary>
    [Parameter]
    public string MainText { get; set; } = "Publish";

    private bool Working => _work.Running;

    private bool MenuOpen { get; set; }

    private string? LastAction { get; set; }

    private int ActionCount { get; set; }

    private string LastActionEcho => LastAction is null
        ? "No action chosen yet."
        : $"Last action: {LastAction} ({ActionCount} in total).";

    private Task HandleMainAsync()
    {
        Choose(MainText);
        return BusyOnClick ? _work.RunAsync() : Task.CompletedTask;
    }

    private void Choose(string action)
    {
        LastAction = action;
        ActionCount++;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _work.Dispose();
        GC.SuppressFinalize(this);
    }
}
