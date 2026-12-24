using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Navigation;

/// <summary>Fourteen tabs, enough for the strip to scroll; the address may name the one to open on (<c>?tab=</c>).</summary>
public partial class TabsOverflowExample
{
    private static readonly IReadOnlyList<int> Numbers = [.. Enumerable.Range(1, 14)];

    private string? Selected { get; set; }

    /// <summary>The key of the tab to open on, such as <c>document-12</c>; the first one without it.</summary>
    [SupplyParameterFromQuery(Name = "tab")]
    private string? Tab { get; set; }

    protected override void OnInitialized() => Selected = Tab ?? "document-1";
}
