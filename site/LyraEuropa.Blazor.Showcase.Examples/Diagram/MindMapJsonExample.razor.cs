using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Diagram;

/// <summary>The stored JSON of a mind map document, shown read-only.</summary>
public partial class MindMapJsonExample
{
    /// <summary>The map whose stored format is shown.</summary>
    [Parameter]
    public LyraMindMapDocument Document { get; set; } = MindMapSample.Create();

    private string Json => Document.ToJson();
}
