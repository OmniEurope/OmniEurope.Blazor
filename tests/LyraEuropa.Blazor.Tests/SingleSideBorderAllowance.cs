namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The rules of the shipped stylesheet allowed to draw a bar on the left side only (owner decision 2026-12-15:
/// only a left-side accent bar is a liseré). None is allowed: the body lines of <c>LyraDataGrid</c> picked through
/// <c>GridLines</c> sit at the end and bottom of their cells, and the underline of the selected tab sits under it,
/// so neither is a left bar and neither needs an entry. This is a closed allowance, not a backlog: an entry needs
/// an owner decision written in <see cref="Reason"/>.
/// </summary>
internal static class SingleSideBorderAllowance
{
    internal const string Reason = "no left-side bar is allowed, owner decision 2026-12-15";

    internal static readonly string[] Selectors = [];
}
