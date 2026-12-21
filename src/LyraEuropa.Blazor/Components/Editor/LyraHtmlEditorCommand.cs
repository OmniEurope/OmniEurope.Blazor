namespace LyraEuropa.Blazor.Components;

/// <summary>One entry of the toolbar of <see cref="LyraHtmlEditor"/>.</summary>
/// <remarks>
/// The toolbar is the list given to <see cref="LyraHtmlEditor.Commands"/>, rendered in order, so an
/// application adds, removes or reorders commands by building its own list, usually from
/// <see cref="LyraHtmlEditorCommands.Default"/>. A built-in command needs only its
/// <see cref="Action"/>: its label and icon come from the editor. A <see cref="LyraHtmlEditorAction.Custom"/>
/// command supplies <see cref="Label"/> and <see cref="Execute"/>, and reaches the document through the
/// <see cref="LyraHtmlEditorCommandContext"/> it receives.
/// </remarks>
/// <param name="Name">A stable identifier, rendered as <c>data-command</c> on the control.</param>
/// <param name="Action">What the command does.</param>
public sealed record LyraHtmlEditorCommand(string Name, LyraHtmlEditorAction Action)
{
    /// <summary>The accessible name and tooltip. Null keeps the localized label of a built-in action.</summary>
    public string? Label { get; init; }

    /// <summary>The icon. Null keeps the icon of a built-in action; a custom command without one shows its label.</summary>
    public LyraIconName? Icon { get; init; }

    /// <summary>
    /// What the command is for, shown under its name in the package tooltip of its toolbar control and
    /// given to assistive technologies as its description (<c>aria-description</c>). Null: the name alone.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Places the command in the "more" menu (⋮) at the end of the toolbar rather than in the bar: the
    /// secondary commands of a long toolbar. False, the default: in the bar, where
    /// <see cref="LyraHtmlEditor.ToolbarRows"/> may still move it to the menu when it does not fit. The
    /// lists (<see cref="LyraHtmlEditorAction.BlockFormat"/>, <see cref="LyraHtmlEditorAction.FontSize"/>,
    /// <see cref="LyraHtmlEditorAction.ChangeCase"/>) always stay in the bar.
    /// </summary>
    public bool Overflow { get; init; }

    /// <summary>The handler of a <see cref="LyraHtmlEditorAction.Custom"/> command.</summary>
    public Func<LyraHtmlEditorCommandContext, Task>? Execute { get; init; }

    /// <summary>
    /// Makes the command a toggle: its button carries <c>aria-pressed</c>, true when this returns
    /// true for the selection at hand (null in the source face or before the first report). Setting
    /// it makes the surface report the selection, and it replaces the built-in pressed state.
    /// </summary>
    public Func<LyraHtmlEditorSelection?, bool>? Pressed { get; init; }

    /// <summary>
    /// When the command can run: its button is disabled while this returns false for the selection at hand
    /// (null in the source face or before the first report), so a contextual tool (table rows, a formula)
    /// keeps its place in the toolbar instead of appearing and vanishing as the caret moves. Setting it makes
    /// the surface report the selection. Null: enabled as before.
    /// </summary>
    public Func<LyraHtmlEditorSelection?, bool>? Enabled { get; init; }

    /// <summary>A command that runs <paramref name="execute"/> when chosen.</summary>
    public static LyraHtmlEditorCommand Create(
        string name,
        string label,
        Func<LyraHtmlEditorCommandContext, Task> execute,
        LyraIconName? icon = null) =>
        new(name, LyraHtmlEditorAction.Custom) { Label = label, Execute = execute, Icon = icon };
}
