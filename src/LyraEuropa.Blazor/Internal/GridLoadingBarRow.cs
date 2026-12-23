using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The loading bar of a grid, last row of its headers: laid over their foot, on the table only, in a row of no height, so
/// nothing moves when it comes or goes and the rows already there stay readable under it.
/// </summary>
internal static class GridLoadingBarRow
{
    /// <summary>The row, <paramref name="finishing"/> once the load is over and the bar runs to its end.</summary>
    internal static RenderFragment Draw(LyraLoadingBarMode mode, bool finishing, int columnSpan) => builder =>
    {
        builder.OpenElement(0, "tr");
        builder.AddAttribute(1, "class", "lyra-data-grid__progress");
        builder.AddAttribute(2, "aria-hidden", "true");
        builder.OpenElement(3, "td");
        builder.AddAttribute(4, "colspan", columnSpan);
        builder.OpenElement(5, "div");
        builder.AddAttribute(6, "class", BarClass(mode, finishing));
        builder.OpenElement(7, "span");
        builder.AddAttribute(8, "class", "lyra-loading-bar__track");
        builder.OpenElement(9, "span");
        builder.AddAttribute(10, "class", "lyra-loading-bar__indicator");
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
    };

    private static string BarClass(LyraLoadingBarMode mode, bool finishing) => CssClassBuilder.Combine([
        "lyra-loading-bar",
        mode == LyraLoadingBarMode.Continuous ? "lyra-loading-bar--continuous" : "lyra-loading-bar--sweep",
        finishing ? "lyra-loading-bar--done" : "lyra-loading-bar--active",
        "lyra-data-grid__loading-bar"
    ]);
}
