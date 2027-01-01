namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The extensions of one <see cref="LyraHtmlEditor"/> taken together: the policy they merge into, the
/// toolbar they arrange, and their shortcuts, inline elements, context menu and table readers, in order.
/// Built again only when the editor's extensions change, so the merged policy stays the same instance
/// and its sanitiser is cached.
/// </summary>
internal sealed class HtmlEditorExtensionSet
{
    internal static HtmlEditorExtensionSet Empty { get; } = new([]);

    private HtmlEditorExtensionSet(IReadOnlyList<LyraHtmlEditorExtension> extensions)
    {
        Source = extensions;
        Policy = extensions.Aggregate((LyraHtmlSanitizerPolicy?)null, (policy, extension) => LyraHtmlSanitizerPolicy.Merge(policy, extension.SanitizerPolicy));
        Shortcuts = [.. extensions.SelectMany(extension => extension.Shortcuts)];
        InlineElements = [.. extensions.SelectMany(extension => extension.InlineElements)];
        ContextMenu = [.. extensions.SelectMany(extension => extension.ContextMenu)];
        TableReaders = [.. extensions.SelectMany(extension => extension.TableReaders)];
        Proofreaders = [.. extensions.Select(extension => extension.Proofreader).OfType<LyraHtmlEditorProofreader>()];
        var keys = Shortcuts.Select(shortcut => shortcut.Normalized).ToList();
        DuplicateShortcut = keys.GroupBy(key => key, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1)?.Key;
        ShortcutKeys = keys;
    }

    internal IReadOnlyList<LyraHtmlEditorExtension> Source { get; }

    /// <summary>The first combination two shortcuts declare, which the editor refuses; null when every one is distinct.</summary>
    internal string? DuplicateShortcut { get; }

    /// <summary>Every extension's policy merged; null when none widens the allow-list.</summary>
    internal LyraHtmlSanitizerPolicy? Policy { get; }

    internal IReadOnlyList<LyraHtmlEditorShortcut> Shortcuts { get; }

    /// <summary>The combinations as the surface script matches them, in the order of <see cref="Shortcuts"/>.</summary>
    internal IReadOnlyList<string> ShortcutKeys { get; }

    internal IReadOnlyList<LyraHtmlEditorInlineElement> InlineElements { get; }

    internal IReadOnlyList<LyraHtmlEditorCommand> ContextMenu { get; }

    internal IReadOnlyList<LyraHtmlEditorTableReader> TableReaders { get; }

    /// <summary>The proofreaders of the extensions that bring one, in order.</summary>
    internal IReadOnlyList<LyraHtmlEditorProofreader> Proofreaders { get; }

    internal bool TracksSelection => Source.Any(extension => extension.TracksSelection)
        || ContextMenu.Any(command => command.Pressed is not null || command.Enabled is not null);

    internal static HtmlEditorExtensionSet For(IReadOnlyList<LyraHtmlEditorExtension>? extensions) =>
        extensions is null || extensions.Count == 0 ? Empty : new(extensions);

    /// <summary>
    /// Whether this set still describes the editor: the same extension instances in the same
    /// order. A parent that passes a new list holding the same extensions on every render keeps the set.
    /// </summary>
    internal bool Matches(IReadOnlyList<LyraHtmlEditorExtension>? extensions) =>
        Source.SequenceEqual(extensions ?? [], ReferenceEqualityComparer.Instance);

    internal IReadOnlyList<LyraHtmlEditorCommand> Arrange(IReadOnlyList<LyraHtmlEditorCommand> toolbar) =>
        Source.Aggregate(toolbar, (current, extension) => extension.ArrangeToolbar(current));

    /// <summary>Every command a shortcut may name: those of the toolbar, then those the extensions bring, then the context menu.</summary>
    internal LyraHtmlEditorCommand? Find(string name, IEnumerable<LyraHtmlEditorCommand> toolbar) =>
        toolbar.Concat(Source.SelectMany(extension => extension.Commands)).Concat(ContextMenu)
            .FirstOrDefault(command => command.Action != LyraHtmlEditorAction.Separator && string.Equals(command.Name, name, StringComparison.Ordinal));

    /// <summary>Checks that every custom command of the toolbar and of the context menu has a handler, and that every shortcut names a command.</summary>
    /// <param name="toolbar">The toolbar as the extensions arranged it.</param>
    /// <param name="editor">The name of the component, as the message of the exception writes it.</param>
    /// <exception cref="InvalidOperationException">A custom command has no handler, or a shortcut names an unknown command.</exception>
    internal void RequireComplete(IReadOnlyList<LyraHtmlEditorCommand> toolbar, string editor)
    {
        var incomplete = toolbar.Concat(ContextMenu)
            .FirstOrDefault(command => command.Action == LyraHtmlEditorAction.Custom && command.Execute is null);
        if (incomplete is not null)
        {
            throw new InvalidOperationException($"The custom command '{incomplete.Name}' of {editor} has no {nameof(LyraHtmlEditorCommand.Execute)} handler.");
        }

        var unknown = Shortcuts.FirstOrDefault(shortcut => Find(shortcut.Command, toolbar) is null);
        if (unknown is not null)
        {
            throw new InvalidOperationException($"The shortcut '{unknown.Keys}' of {editor} names the command '{unknown.Command}', which none of its toolbar, extensions or context menu holds.");
        }
    }

    internal async Task NotifySelectionAsync(LyraHtmlEditorSelection selection)
    {
        foreach (var extension in Source.Where(extension => extension.TracksSelection))
        {
            await extension.OnSelectionChangedAsync(selection);
        }
    }
}
