namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <c>--lyra-card-border-width</c> is a documented theme hook (docs/foundation-components.md, "Liseré des
/// cartes"): setting it to 0 removes the frame of the surfaces drawn like a card, and of those only. These
/// tests fix which rules of the stylesheet read it, so adding a reader forces the documented list to follow.
/// </summary>
public sealed class CardBorderWidthHookTests
{
    private const string Hook = "var(--lyra-card-border-width";

    // The selectors that read the hook, as documented: the card, the accordion, the date calendar, the
    // grid, spreadsheet, gantt, editors, viewers, diff, mind map, log, code, kanban and sortable list surfaces.
    private static readonly string[] Readers =
    [
        ".lyra-accordion",
        ".lyra-calendar",
        ".lyra-card",
        ".lyra-card::before",
        ".lyra-code-block",
        ".lyra-code-editor",
        ".lyra-code-viewer",
        ".lyra-data-grid__frame",
        ".lyra-data-grid__viewport",
        ".lyra-diff-viewer",
        ".lyra-gantt__body",
        ".lyra-html-editor",
        ".lyra-kanban__card",
        ".lyra-log-viewer__viewport",
        ".lyra-mindmap-properties",
        ".lyra-mindmap__frame",
        ".lyra-sortable__item",
        ".lyra-spreadsheet__formula-bar",
        ".lyra-spreadsheet__viewport",
        ".lyra-unified-diff__file"
    ];

    // Frames that stay drawn whatever the hook says: they read --lyra-border-width.
    private static readonly string[] NonReaders =
    [
        ".lyra-settings-tile",
        ".lyra-stat-tile",
        ".lyra-nav-tile",
        ".lyra-fact-tile",
        ".lyra-header",
        ".lyra-upload__file",
        ".lyra-menu",
        ".lyra-popover__panel"
    ];

    [Fact]
    public void TheRulesThatReadTheHook_AreExactlyTheDocumentedSurfaces()
    {
        var selectors = ShippedLookTests.Rules()
            .Where(rule => rule.Body.Contains(Hook, StringComparison.Ordinal))
            .SelectMany(rule => rule.Selector.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(Readers.Order(StringComparer.Ordinal), selectors);
    }

    [Fact]
    public void EveryReader_FallsBackToTheGeneralBorderWidth_SoAnUnsetHookChangesNothing()
    {
        foreach (var rule in ShippedLookTests.Rules().Where(rule => rule.Body.Contains(Hook, StringComparison.Ordinal) && !rule.Selector.EndsWith("::before", StringComparison.Ordinal)))
        {
            Assert.Matches(@"var\(--lyra-card-border-width, var\(--lyra-border-width(, 1px)?\)\)", rule.Body);
        }
    }

    [Fact]
    public void TheTilesAndFields_DoNotReadTheHook()
    {
        foreach (var selector in NonReaders)
        {
            var body = ShippedLookTests.Body(selector);
            Assert.DoesNotContain(Hook, body, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheHook_IsUnsetOnTheRootAndOnEveryThemeScope_SoANestedScopeDoesNotInheritIt()
    {
        Assert.Contains("--lyra-card-border-width: initial", ShippedLookTests.ShapeDefaults(), StringComparison.Ordinal);
    }
}
