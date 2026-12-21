namespace LyraEuropa.Blazor.Components;

/// <summary>What a portal entry holds; it names the entry's modifier class (<c>lyra-overlay-portal__entry--{kind}</c>).</summary>
internal enum LyraPortalKind
{
    /// <summary>The menu of an <see cref="Components.LyraContextMenu"/>.</summary>
    ContextMenu,

    /// <summary>The menu of an <see cref="Components.LyraOverflowMenu"/>.</summary>
    OverflowMenu,

    /// <summary>The menu of an <see cref="Components.LyraSplitButton"/>.</summary>
    SplitButtonMenu,

    /// <summary>The menu of an <see cref="Components.LyraProfileMenu"/>.</summary>
    ProfileMenu
}
