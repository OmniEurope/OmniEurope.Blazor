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

    internal async Task NotifySelectionAsync(LyraHtmlEditorSelection selection)
    {
        foreach (var extension in Source.Where(extension => extension.TracksSelection))
        {
            await extension.OnSelectionChangedAsync(selection);
        }
    }
}
