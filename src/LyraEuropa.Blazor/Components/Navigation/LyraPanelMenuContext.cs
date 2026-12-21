namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What a panel menu tells the items nested inside it. An item has to know it is down to its icon:
/// with no room for a label and no chevron to click, its own icon is the only thing left that can
/// open the group, so it stops navigating and starts unfolding.
/// </summary>
/// <param name="Display">How items render, after the sidebar has had its say.</param>
internal sealed record LyraPanelMenuContext(LyraPanelMenuDisplay Display)
{
    public bool IconsOnly => Display == LyraPanelMenuDisplay.Icon;

    /// <summary>Opens the sidebar the menu is nested in, when there is one that can be opened.</summary>
    public Func<Task>? ExpandSidebar { get; init; }

    /// <summary>The entries at the first level of the menu, which arbitrate between themselves which one is current.</summary>
    public LyraPanelMenuSiblings Siblings { get; init; } = new();

    /// <summary>The menu's navigation guard, <see cref="LyraPanelMenu.CanNavigate"/>.</summary>
    public Func<string, Task<bool>>? CanNavigate { get; init; }

    /// <summary>The text the menu is narrowed by, <see cref="LyraPanelMenuFilter.None"/> when it is not.</summary>
    public LyraPanelMenuFilter Filter { get; init; } = LyraPanelMenuFilter.None;

    /// <summary>Tells the menu an entry came or went while it is filtered, so its "no match" line follows.</summary>
    public Action? ItemsChanged { get; init; }
}
