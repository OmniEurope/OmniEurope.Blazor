using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Actions;

/// <summary>A single button whose variant, size, type, content and states are parameters.</summary>
public partial class ButtonsExample : IDisposable
{
    private readonly SimulatedWork _work = new();

    /// <summary>What the button means; the colour follows the role.</summary>
    [Parameter]
    public LyraButtonVariant Variant { get; set; } = LyraButtonVariant.Primary;

    /// <summary>The size of the button.</summary>
    [Parameter]
    public LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    /// <summary>The native type: Submit sends the form, Reset clears it, Button does neither.</summary>
    [Parameter]
    public LyraButtonType ButtonType { get; set; } = LyraButtonType.Button;

    /// <summary>Whether the button shows its icon alone, its name then carried by the accessible label.</summary>
    [Parameter]
    public bool IconOnly { get; set; }

    /// <summary>Whether the button is disabled.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Whether the button is busy, set by hand.</summary>
    [Parameter]
    public bool Busy { get; set; }

    /// <summary>Whether each click simulates two seconds of work, the way a real save would.</summary>
    [Parameter]
    public bool BusyOnClick { get; set; } = true;

    /// <summary>The busy state a click starts, distinct from <see cref="Busy"/>.</summary>
    private bool Working => _work.Running;

    private int ClickCount { get; set; }

    private int SubmitCount { get; set; }

    private ButtonSample Current => ButtonSample.Of(Variant);

    private Task HandleClickAsync()
    {
        ClickCount++;
        return BusyOnClick ? _work.RunAsync() : Task.CompletedTask;
    }

    private void HandleSubmit() => SubmitCount++;

    private void ResetCounters()
    {
        ClickCount = 0;
        SubmitCount = 0;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _work.Dispose();
        GC.SuppressFinalize(this);
    }
}
