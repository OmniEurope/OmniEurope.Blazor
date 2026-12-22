using Bunit;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary><see cref="LyraJournalRules"/>: the life of a rule, the count shown before it is saved, and what a refusal leaves on screen.</summary>
public sealed class JournalRulesTests : LyraBunitContext
{
    private readonly JournalTestSource _source = new();

    private IRenderedComponent<LyraComponentsHost> RenderRules(Action<ComponentParameterCollectionBuilder<LyraJournalRules>>? more = null) =>
        Render<LyraComponentsHost>(host => host
            .Add(component => component.OverlayService, Services.GetRequiredService<LyraOverlayService>())
            .AddChildContent<LyraJournalRules>(rules =>
            {
                rules.Add(component => component.Source, _source).Add(component => component.Capabilities, _source.Capabilities);
                more?.Invoke(rules);
            }));

    private static Task TypeAsync(IRenderedComponent<LyraComponentsHost> page, int field, string? text) =>
        page.InvokeAsync(() => page.FindComponents<LyraTextBox>()[field].Instance.ValueChanged.InvokeAsync(text));

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<LyraComponentsHost> page, string name) => page.FindAll("button")
        .First(button => button.TextContent.Trim() == name || button.GetAttribute("aria-label") == name);

    [Fact]
    public async Task ARule_IsCounted_Added_Switched_Changed_AndDeleted()
    {
        using var culture = CultureScope.Use("en-IE");
        var page = RenderRules();
        Assert.Contains("No exclusion rule yet.", page.Markup, StringComparison.Ordinal);
        Assert.True(Button(page, "Add the rule").HasAttribute("disabled"));

        await TypeAsync(page, 0, " heartbeat ");
        await TypeAsync(page, 1, "Shop");
        Assert.Contains("Matching lines: 9", page.Markup, StringComparison.Ordinal);
        await Button(page, "Add the rule").ClickAsync(new());
        Assert.Contains("Exclusion rule added.", page.Markup, StringComparison.Ordinal);
        Assert.Contains("Category contains: Shop", page.Markup, StringComparison.Ordinal);
        Assert.Equal(new LyraJournalRuleDraft("heartbeat", "Shop"), _source.Rules[0].Rule);

        await page.InvokeAsync(() => page.FindComponent<LyraSwitch<bool>>().Instance.ValueChanged.InvokeAsync(false));
        Assert.False(_source.Rules[0].Rule.Enabled);
        Assert.Contains("Exclusion rule switched off.", page.Markup, StringComparison.Ordinal);

        await Button(page, "Edit the rule").ClickAsync(new());
        await TypeAsync(page, 0, "beat");
        await TypeAsync(page, 1, " ");
        await Button(page, "Save").ClickAsync(new());
        // A change keeps a rule that was off, off.
        Assert.Equal(new LyraJournalRuleDraft("beat", null, LyraJournalRuleMatch.Contains, false), _source.Rules[0].Rule);
        await page.InvokeAsync(() => page.FindComponent<LyraSwitch<bool>>().Instance.ValueChanged.InvokeAsync(true));
        Assert.True(_source.Rules[0].Rule.Enabled);

        // A click that opens a confirmation completes once it is answered.
        var left = Button(page, "Delete the rule").ClickAsync(new());
        await Button(page, "Cancel").ClickAsync(new());
        await left;
        Assert.Single(_source.Rules);
        await Button(page, "Edit the rule").ClickAsync(new());
        var deleted = Button(page, "Delete the rule").ClickAsync(new());
        await Button(page, "Delete").ClickAsync(new());
        await deleted;
        await Eventually.UntilAsync(() => _source.Rules.Count == 0);
        // The form described the rule that is gone.
        page.WaitForAssertion(() => Assert.True(Button(page, "Add the rule").HasAttribute("disabled")));
        // Added, changed twice, saved and deleted: each time the button pressed is gone or disabled, and the focus stays in the dialog.
        page.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke(calledTimes: 5));
    }

    [Fact]
    public async Task ADeletion_LeavesTheRuleBeingChangedAlone()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Rules.Add(new LyraJournalRule("a", new LyraJournalRuleDraft("first")));
        _source.Rules.Add(new LyraJournalRule("b", new LyraJournalRuleDraft("second")));
        var page = RenderRules();

        await page.FindAll("button[aria-label='Edit the rule']")[0].ClickAsync(new());
        var deleted = page.FindAll("button[aria-label='Delete the rule']")[1].ClickAsync(new());
        await Button(page, "Delete").ClickAsync(new());
        await deleted;

        await Eventually.UntilAsync(() => _source.Rules.Count == 1);
        Assert.Equal("first", page.FindComponents<LyraTextBox>()[0].Instance.Value);
        await Button(page, "Cancel").ClickAsync(new());
        Assert.Null(page.FindComponents<LyraTextBox>()[0].Instance.Value);
    }

    [Fact]
    public async Task AnExactRule_SaysSo_AndStaysExact()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Rules.Add(new LyraJournalRule("a", new LyraJournalRuleDraft("first", "Shop.Orders", LyraJournalRuleMatch.Exact)));
        var page = RenderRules();
        Assert.Contains("Category: Shop.Orders", page.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("Matching lines", page.Markup, StringComparison.Ordinal);

        await Button(page, "Edit the rule").ClickAsync(new());
        Assert.Contains("Category is exactly", page.Markup, StringComparison.Ordinal);
        await Button(page, "Save").ClickAsync(new());

        Assert.Equal(LyraJournalRuleMatch.Exact, _source.Rules[0].Rule.CategoryMatch);
    }

    [Fact]
    public void ASourceThatOnlyKnowsExactRules_AsksForAWholeCategory_AndOffersNoChange()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Rules.Add(new LyraJournalRule("a", new LyraJournalRuleDraft("first")));
        _source.Capabilities = new LyraJournalCapabilities { NewRuleMatch = LyraJournalRuleMatch.Exact, MaxRulePatternLength = 300, MaxRuleCategoryLength = 200 };

        var page = RenderRules(rules => rules.Add(component => component.InitialPattern, "from a line"));

        Assert.Contains("Category is exactly", page.Markup, StringComparison.Ordinal);
        Assert.Equal("from a line", page.FindComponents<LyraTextBox>()[0].Instance.Value);
        Assert.Equal(["300", "200"], page.FindAll("input[maxlength]").Select(input => input.GetAttribute("maxlength")));
        Assert.Empty(page.FindAll("button[aria-label='Edit the rule']"));
    }

    [Fact]
    public async Task ARefusal_StaysOnScreen_AndKeepsWhatWasTyped()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Failures[nameof(ILyraJournalSource.AddRuleAsync)] = new LyraJournalException(LyraJournalError.Conflict);
        var page = RenderRules(rules => rules.Add(component => component.InitialPattern, "twice"));

        await Button(page, "Add the rule").ClickAsync(new());

        Assert.NotEmpty(page.FindComponents<LyraAlert>());
        Assert.Equal("twice", page.FindComponents<LyraTextBox>()[0].Instance.Value);
        _source.Failures.Clear();
        await TypeAsync(page, 0, "once");
        Assert.Empty(page.FindComponents<LyraAlert>());
    }

    [Fact]
    public void RulesThatCannotBeRead_AreSaid()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Failures[nameof(ILyraJournalSource.GetRulesAsync)] = new HttpRequestException("gone");

        var page = RenderRules();

        Assert.Single(page.FindComponents<LyraAlert>());
        Assert.DoesNotContain("No exclusion rule yet.", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnreadableOrPartialList_IsSaid()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.RuleList = new LyraJournalRuleList([], Failed: true, Truncated: true);

        var page = RenderRules();

        Assert.Equal(2, page.FindComponents<LyraAlert>().Count);
        Assert.DoesNotContain("No exclusion rule yet.", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ASlowerAnswerToAnEarlierText_NeverReplacesTheLast()
    {
        using var culture = CultureScope.Use("en-IE");
        var page = RenderRules();
        var slow = new TaskCompletionSource();
        _source.RuleGates.Enqueue(slow);

        var first = TypeAsync(page, 0, "ab");
        await TypeAsync(page, 0, "abcd");
        await page.InvokeAsync(slow.SetResult);
        await first;

        Assert.Contains("Matching lines: 4", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnEarlierReadingThatFails_NeverHidesTheLast()
    {
        var page = RenderRules();
        var slow = new TaskCompletionSource();
        _source.RuleGates.Enqueue(slow);
        var first = TypeAsync(page, 0, "ab");
        await TypeAsync(page, 0, "abcd");

        await page.InvokeAsync(() => slow.SetException(new HttpRequestException("gone")));
        await first;

        Assert.Empty(page.FindComponents<LyraAlert>());
    }

    [Fact]
    public async Task AnotherSource_StartsTheRulesOver()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Rules.Add(new LyraJournalRule("a", new LyraJournalRuleDraft("first")));
        var rules = Render<LyraJournalRules>(parameters => parameters.Add(component => component.Source, _source));
        await rules.InvokeAsync(() => rules.FindComponents<LyraTextBox>()[0].Instance.ValueChanged.InvokeAsync("typed"));
        var other = new JournalTestSource();
        other.Rules.Add(new LyraJournalRule("b", new LyraJournalRuleDraft("second")));

        rules.Render(parameters => parameters.Add(component => component.Source, other));

        rules.WaitForAssertion(() => Assert.Contains("second", rules.Markup, StringComparison.Ordinal));
        Assert.DoesNotContain("first", rules.Markup, StringComparison.Ordinal);
        Assert.Null(rules.FindComponents<LyraTextBox>()[0].Instance.Value);
    }

    [Fact]
    public async Task OnlyAChangeThatApplies_IsTold()
    {
        using var culture = CultureScope.Use("en-IE");
        var changes = 0;
        _source.Failures[nameof(ILyraJournalSource.AddRuleAsync)] = new LyraJournalException(LyraJournalError.Conflict);
        var page = RenderRules(rules => rules.Add(component => component.InitialPattern, "twice").Add(component => component.OnChanged, () => changes++));

        await Button(page, "Add the rule").ClickAsync(new());
        Assert.Equal(0, changes);
        _source.Failures.Clear();
        await Button(page, "Add the rule").ClickAsync(new());

        Assert.Equal(1, changes);
    }
}
