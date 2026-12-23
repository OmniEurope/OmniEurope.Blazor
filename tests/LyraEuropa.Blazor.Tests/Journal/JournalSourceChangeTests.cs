using Bunit;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>
/// Another source shown while an action asked on the first one is still under way: the action ends where it was asked, its
/// outcome is told, and nothing of it reaches the lines, the rules or the form of the source now on screen.
/// </summary>
public sealed class JournalSourceChangeTests : JournalStageContext
{
    private readonly JournalTestSource _second = new();
    private readonly HeldJournalSource _other;
    private readonly IDisposable _culture = CultureScope.Use("en-IE");
    private ILyraJournalSource _given;
    private int _changes;

    public JournalSourceChangeTests()
    {
        _other = new HeldJournalSource(_second);
        _given = _source;
        // Answers that really come later, as those of a server do, on both sides.
        foreach (var member in new[] { nameof(ILyraJournalSource.GetCapabilitiesAsync), nameof(ILyraJournalSource.GetFilesAsync), nameof(ILyraJournalSource.GetRulesAsync) })
        {
            _source.Holds[member] = async _ => await Task.Yield();
            _other.Holds[member] = async _ => await Task.Yield();
        }
    }

    protected override void Dispose(bool disposing)
    {
        _culture.Dispose();
        base.Dispose(disposing);
    }

    private static void Give(IRenderedComponent<JournalStage> stage, ILyraJournalSource source) =>
        stage.Render(parameters => parameters.Add(component => component.Source, source));

    /// <summary>The rules on their own, on a settings page: the same component goes from one source to the other.</summary>
    private IRenderedComponent<LyraComponentsHost> RenderRules() => Render<LyraComponentsHost>(host => host
        .Add(component => component.OverlayService, Services.GetRequiredService<LyraOverlayService>())
        .Add(component => component.ChildContent, Rules()));

    private void Give(IRenderedComponent<LyraComponentsHost> page, ILyraJournalSource source)
    {
        _given = source;
        page.Render(parameters => parameters.Add(component => component.ChildContent, Rules()));
    }

    private RenderFragment Rules() => builder =>
    {
        builder.OpenComponent<LyraJournalRules>(0);
        builder.AddComponentParameter(1, nameof(LyraJournalRules.Source), _given);
        builder.AddComponentParameter(2, nameof(LyraJournalRules.OnChanged), EventCallback.Factory.Create(this, () => _changes++));
        builder.CloseComponent();
    };

    private static LyraTextBox Pattern(IRenderedComponent<IComponent> page) =>
        page.FindComponent<LyraJournalRules>().FindComponents<LyraTextBox>()[0].Instance;

    private static Task TypeAsync(IRenderedComponent<IComponent> page, string text) =>
        page.InvokeAsync(() => Pattern(page).ValueChanged.InvokeAsync(text));

    private static bool Busy(IRenderedComponent<IComponent> page) =>
        page.FindComponent<LyraJournalRules>().FindComponents<LyraButton>()[0].Instance.Busy;

    private static AngleSharp.Dom.IElement Named(IRenderedComponent<IComponent> page, string name) => page.FindAll("button")
        .First(button => button.TextContent.Trim() == name || button.GetAttribute("aria-label") == name);

    private static void Shows(IRenderedComponent<IComponent> page, string text) =>
        page.WaitForAssertion(() => Assert.Contains(text, page.Markup, StringComparison.Ordinal));

    private void OneRuleEach()
    {
        _journal.Rules.Add(new LyraJournalRule("1", new LyraJournalRuleDraft("of the first")));
        _second.Rules.Add(new LyraJournalRule("1", new LyraJournalRuleDraft("of the second")));
    }

    private static void End(TaskCompletionSource answer, bool refused)
    {
        if (refused)
        {
            answer.SetException(new LyraJournalException(LyraJournalError.Conflict));
        }
        else
        {
            answer.SetResult();
        }
    }

    // Sources that answer at once keep the same component from one to the other; the others have it drawn again.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InThePage_ADeletionConfirmedLater_DeletesTheRuleThatWasNamed(bool answersAtOnce)
    {
        if (answersAtOnce)
        {
            _source.Holds.Clear();
            _other.Holds.Clear();
        }

        OneRuleEach();
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(stage.FindAll(".lyra-page-header__menu button")));
        await ChooseAsync(stage, "Exclusion rules");
        Shows(stage, "of the first");
        var deletion = Button(stage, "Delete the rule").ClickAsync(new());
        stage.WaitForAssertion(() => Button(stage, "Delete"));

        Give(stage, _other);
        Shows(stage, "of the second");
        await Button(stage, "Delete").ClickAsync(new());
        await deletion;

        Assert.Empty(_second.Writes);
        Assert.Equal(["DeleteRuleAsync 1"], _journal.Writes);
        await NothingEscapesAsync(stage);
    }

    [Fact]
    public async Task OnTheirOwn_ADeletionConfirmedLater_DeletesTheRuleThatWasNamed()
    {
        OneRuleEach();
        var page = RenderRules();
        Shows(page, "of the first");
        var deletion = Named(page, "Delete the rule").ClickAsync(new());
        page.WaitForAssertion(() => Named(page, "Delete"));

        Give(page, _other);
        Shows(page, "of the second");
        await Named(page, "Delete").ClickAsync(new());
        await deletion;

        Assert.Empty(_second.Writes);
        Assert.Equal(["DeleteRuleAsync 1"], _journal.Writes);
        Shows(page, "Exclusion rule deleted.");
        Assert.Contains("of the second", page.Markup, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, "Exclusion rule added.")]
    [InlineData(true, "This rule already exists.")]
    public async Task InThePage_ARuleThatEndsLater_LeavesTheFormOfTheOtherSource(bool refused, string told)
    {
        // The other source answers at once: the same form then goes from one to the other.
        _other.Holds.Clear();
        _source.Holds.Clear();
        var answer = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.AddRuleAsync)] = _ => answer.Task;
        var stage = RenderStage();
        await ChooseAsync(stage, "Exclusion rules");
        stage.WaitForAssertion(() => Assert.Single(stage.FindComponents<LyraJournalRules>()));
        await TypeAsync(stage, "first");
        var adding = Button(stage, "Add the rule").ClickAsync(new());

        Give(stage, _other);
        await TypeAsync(stage, "typed for the second");
        await stage.InvokeAsync(() => End(answer, refused));
        await adding;

        Assert.Equal("typed for the second", Pattern(stage).Value);
        Assert.DoesNotContain("already exists", stage.FindComponent<LyraJournalRules>().Markup, StringComparison.Ordinal);
        Shows(stage, told);
        Assert.Empty(_second.Writes);
        await NothingEscapesAsync(stage);
    }

    [Theory]
    [InlineData(false, "Exclusion rule added.")]
    [InlineData(true, "This rule already exists.")]
    public async Task OnTheirOwn_ARuleThatEndsLater_LeavesTheFormOfTheOtherSource(bool refused, string told)
    {
        OneRuleEach();
        var answer = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.AddRuleAsync)] = _ => answer.Task;
        var page = RenderRules();
        Shows(page, "of the first");
        await TypeAsync(page, "first");
        var adding = Named(page, "Add the rule").ClickAsync(new());

        Give(page, _other);
        Shows(page, "of the second");
        await TypeAsync(page, "typed for the second");
        var asked = _other.Asked.Count;
        await page.InvokeAsync(() => End(answer, refused));
        await adding;

        Assert.Equal("typed for the second", Pattern(page).Value);
        Assert.DoesNotContain("already exists", page.FindComponent<LyraJournalRules>().Markup, StringComparison.Ordinal);
        Shows(page, told);
        Assert.Equal(asked, _other.Asked.Count);
        // What applied is told to the host, whatever the rules show since.
        Assert.Equal(refused ? 0 : 1, _changes);
    }

    [Fact]
    public async Task TheFormOfTheOtherSource_IsFree_AndStaysBusyWithItsOwnRuleOnly()
    {
        OneRuleEach();
        var first = new TaskCompletionSource();
        var second = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.AddRuleAsync)] = _ => first.Task;
        _other.Holds[nameof(ILyraJournalSource.AddRuleAsync)] = _ => second.Task;
        var page = RenderRules();
        Shows(page, "of the first");
        await TypeAsync(page, "first");
        var adding = Named(page, "Add the rule").ClickAsync(new());
        Assert.True(Busy(page));

        Give(page, _other);
        Shows(page, "of the second");
        Assert.False(Busy(page));
        await TypeAsync(page, "second");
        var addingToTheOther = Named(page, "Add the rule").ClickAsync(new());
        await page.InvokeAsync(first.SetResult);
        await adding;

        Assert.True(Busy(page));
        Assert.Equal("second", Pattern(page).Value);
        await page.InvokeAsync(second.SetResult);
        await addingToTheOther;
        Assert.False(Busy(page));
        Assert.Null(Pattern(page).Value);
        Assert.Equal(["of the second", "second"], _second.Rules.Select(rule => rule.Rule.Pattern));
    }

    // From the first source to the other and back: the form was started over twice, but the rule is one of those shown.
    [Fact]
    public async Task BackToTheFirstSource_ARuleThatEndsLater_IsListed_AndLeavesTheForm()
    {
        OneRuleEach();
        var answer = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.AddRuleAsync)] = _ => answer.Task;
        var page = RenderRules();
        Shows(page, "of the first");
        await TypeAsync(page, "added meanwhile");
        var adding = Named(page, "Add the rule").ClickAsync(new());

        Give(page, _other);
        Shows(page, "of the second");
        Give(page, _source);
        Shows(page, "of the first");
        await TypeAsync(page, "typed since");
        await page.InvokeAsync(answer.SetResult);
        await adding;

        Assert.Equal("typed since", Pattern(page).Value);
        Assert.Contains("added meanwhile", page.FindComponent<LyraJournalRules>().Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ARuleOfTheFirstSource_DoesNotHaveTheLinesOfTheOtherReadAgain()
    {
        _other.Holds.Clear();
        _source.Holds.Clear();
        _second.With(2);
        var answer = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.AddRuleAsync)] = _ => answer.Task;
        var stage = RenderStage();
        await ChooseAsync(stage, "Exclusion rules");
        stage.WaitForAssertion(() => Assert.Single(stage.FindComponents<LyraJournalRules>()));
        await TypeAsync(stage, "first");
        var adding = Button(stage, "Add the rule").ClickAsync(new());
        Give(stage, _other);
        stage.WaitForAssertion(() => Assert.Equal(2, Rows(stage).Length));
        await NothingEscapesAsync(stage);
        var asked = _other.Asked.Count;

        await stage.InvokeAsync(answer.SetResult);
        await adding;
        await NothingEscapesAsync(stage);

        Assert.Single(_journal.Rules);
        Assert.Equal(asked, _other.Asked.Count);
    }

    // The files are read again after a purge: another source shown during that reading is not concerned.
    [Fact]
    public async Task APurgeOfTheFirstSource_DoesNotHaveTheLinesOfTheOtherReadAgain()
    {
        _second.With(2);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(stage.FindAll(".lyra-page-header__menu button")));
        var purge = await ChooseAsync(stage, "Purge old files");
        Shows(stage, "deleted for good: 2");
        var files = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.GetFilesAsync)] = _ => files.Task;
        await Button(stage, "Delete").ClickAsync(new());
        Shows(stage, "Log files deleted: 2.");
        Give(stage, _other);
        stage.WaitForAssertion(() => Assert.Equal(2, Rows(stage).Length));
        await NothingEscapesAsync(stage);
        var asked = _other.Asked.Count;

        await stage.InvokeAsync(files.SetResult);
        await purge;
        await NothingEscapesAsync(stage);

        Assert.Equal(asked, _other.Asked.Count);
    }

    // The host may keep the tab where changing it takes a moment, and give another source meanwhile.
    [Fact]
    public async Task ATabOfTheFirstSource_DoesNotHaveTheLinesOfTheOtherReadAgain()
    {
        _journal.With(1);
        _second.With(2);
        var kept = new TaskCompletionSource();
        var stage = RenderStage(new() { [nameof(LyraSystemJournalPage.ExcludedChanged)] = EventCallback.Factory.Create<bool>(this, _ => kept.Task) });
        stage.WaitForAssertion(() => Assert.Single(Rows(stage)));
        var tab = stage.FindAll("[role=tab]")[1].ClickAsync(new());
        Give(stage, _other);
        stage.WaitForAssertion(() => Assert.Equal(2, Rows(stage).Length));
        await NothingEscapesAsync(stage);
        var asked = _other.Asked.Count;

        await stage.InvokeAsync(kept.SetResult);
        await tab;
        await NothingEscapesAsync(stage);

        Assert.Equal(asked, _other.Asked.Count);
    }

    // Kept until the page is left, the cancellation of every source shown would add up in a page that stays open all day.
    [Fact]
    public async Task ASourceThatIsLeft_KeepsNothingOfItsCancellation()
    {
        CancellationToken given = default;
        _source.Holds[nameof(ILyraJournalSource.GetVersionAsync)] = _ => Task.CompletedTask;
        _source.Holds[nameof(ILyraJournalSource.GetFilesAsync)] = token =>
        {
            given = token;
            return Task.CompletedTask;
        };
        var stage = RenderStage();
        await Eventually.UntilAsync(() => given.CanBeCanceled);

        Give(stage, _other);

        Assert.True(given.IsCancellationRequested);
        Assert.Throws<ObjectDisposedException>(() => given.WaitHandle);
        await NothingEscapesAsync(stage);
    }
}
