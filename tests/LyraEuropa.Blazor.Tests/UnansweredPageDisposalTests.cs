using System.Diagnostics;
using Bunit;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A WebView host attaches a reloaded page only once every component of the former page is disposed, and the former page
/// never answers the calls made to it: a disposal that waits for one of them without limit leaves the window blank. Every
/// component that releases a script ends its disposal whatever the page does, within one limit however many releases it
/// chains, and a page that was only slow still sees its module released.
/// </summary>
public sealed class UnansweredPageDisposalTests : LyraBunitContext
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private static CancellationToken Token => Xunit.TestContext.Current.CancellationToken;

    private SilentPage Install(SilentPage page)
    {
        Services.AddSingleton<IJSRuntime>(page);
        return page;
    }

    /// <summary>Disposes while the page is silent; the page answers afterwards, a failed disposal included, so that the test itself ends.</summary>
    private static async Task DisposeThenAnswerAsync(IAsyncDisposable disposed, SilentPage page)
    {
        try
        {
            await disposed.DisposeAsync().AsTask().WaitAsync(Patience, Token);
        }
        finally
        {
            page.AnswerAll();
        }
    }

    [Theory]
    [InlineData("import")]
    [InlineData("installPackageTooltips")]
    [InlineData("attachContentFit")]
    public async Task Grid_WhoseRenderHoldsItsGateOnACallThePageNeverAnswers_IsDisposed_AndReleasesItsModuleIfThePageAnswersLate(string call)
    {
        var page = Install(new SilentPage { SilentFrom = call });
        var grid = Render<LyraDataGrid<int>>(parameters => parameters.Add(component => component.Items, [1, 2, 3]));
        Assert.Equal(1, page.Pending);

        await DisposeThenAnswerAsync(grid.Instance, page);
        while (page.Modules.Count == 0)
        {
            await Task.Delay(5, Token);
        }

        await Assert.Single(page.Modules).Released.Task.WaitAsync(Patience, Token);
    }

    [Fact]
    public async Task SelectOnFocus_WhoseScriptNeverArrives_IsDisposed_AndReleasesItsModuleIfThePageAnswersLate()
    {
        var page = Install(new SilentPage { SilentFrom = "import" });
        var bound = new BoundModel();
        var box = Render<LyraTextBox>(parameters => parameters.Add(component => component.ValueExpression, () => bound.Text).Add(component => component.SelectOnFocus, true));
        Assert.Equal(1, page.Pending);

        await DisposeThenAnswerAsync(box.Instance, page);
        while (page.Modules.Count == 0)
        {
            await Task.Delay(5, Token);
        }

        await Assert.Single(page.Modules).Released.Task.WaitAsync(Patience, Token);
    }

    [Fact]
    public async Task Preferences_WhoseScriptNeverAnswersTheirRelease_AreDisposed()
    {
        var page = Install(new SilentPage());
        var preferences = Services.GetRequiredService<LyraPreferences>();
        await preferences.GetAsync<string>("theme", Token);
        page.GoSilent();

        await DisposeThenAnswerAsync(preferences, page);

        Assert.True(page.Pending > 0);
        await Assert.Single(page.Modules).Released.Task.WaitAsync(Patience, Token);
    }

    /// <summary>What the drawn fields are bound to.</summary>
    private sealed class BoundModel
    {
        public string Text { get; } = "a";
        public int Number { get; } = 1;
        public IReadOnlyList<string> Texts { get; } = [];
    }

    private static readonly LyraOption<string>[] Options = [new("a", "A"), new("b", "B")];

    /// <summary>Every component of the package that releases a script, drawn so that it holds one.</summary>
    private static readonly Dictionary<Type, Func<BunitContext, IAsyncDisposable>> Holders = Drawings(new BoundModel());

    private static Dictionary<Type, Func<BunitContext, IAsyncDisposable>> Drawings(BoundModel bound) => new()
    {
        [typeof(LyraArcGauge)] = context => context.Render<LyraArcGauge>().Instance,
        [typeof(LyraAutocomplete<>)] = context => context.Render<LyraAutocomplete<string>>(p => p.Add(c => c.ValueExpression, () => bound.Text).Add(c => c.Search, (_, _) => Task.FromResult<IReadOnlyList<LyraOption<string>>>(Options))).Instance,
        [typeof(LyraBackToTop)] = context => context.Render<LyraBackToTop>().Instance,
        [typeof(LyraBootSplash)] = context => context.Render<LyraBootSplash>().Instance,
        [typeof(LyraChart)] = context => context.Render<LyraChart>(p => p.Add(c => c.MaxHeight, "200px")).Instance,
        [typeof(LyraCodeBlock)] = context => Clicked(context.Render<LyraCodeBlock>(p => p.Add(c => c.Code, "var a = 1;"))),
        [typeof(LyraCodeEditor)] = context => context.Render<LyraCodeEditor>(p => p.Add(c => c.ValueExpression, () => bound.Text)).Instance,
        [typeof(LyraCodeViewer)] = context => Copied(context.Render<LyraCodeViewer>(p => p.Add(c => c.Code, "var a = 1;"))),
        [typeof(LyraConnectionOverlay)] = context => context.Render<LyraConnectionOverlay>().Instance,
        [typeof(LyraContextMenu)] = context => context.Render<LyraContextMenu>(p => p.Add(c => c.Open, true)).Instance,
        [typeof(LyraCopyButton)] = context => Clicked(context.Render<LyraCopyButton>(p => p.Add(c => c.Text, "a"))),
        [typeof(LyraDataGrid<>)] = context => context.Render<LyraDataGrid<int>>(p => p.Add(c => c.Items, [1, 2, 3])).Instance,
        [typeof(LyraDataList<>)] = context => context.Render<LyraDataList<int>>(p => p.Add(c => c.Items, [1, 2, 3]).Add(c => c.Virtualize, true)
            .Add(c => c.ItemTemplate, item => builder => builder.AddContent(0, item))).Instance,
        [typeof(LyraDialog)] = context => context.Render<LyraDialog>(p => p.Add(c => c.Open, true).Add(c => c.Title, "Titre")).Instance,
        [typeof(LyraDiffViewer)] = context => context.Render<LyraDiffViewer>().Instance,
        [typeof(LyraDocumentEditor)] = context => context.Render<LyraDocumentEditor>(p => p.Add(c => c.Document, new LyraDocument([]))).Instance,
        [typeof(LyraDocumentViewer)] = context => context.Render<LyraDocumentViewer>().Instance,
        [typeof(LyraFactTile)] = context => context.Render<LyraFactTile>(p => p.Add(c => c.Title, "Titre")).Instance,
        [typeof(LyraFieldset)] = context => context.Render<LyraFieldset>(p => p.Add(c => c.Collapsible, true).Add(c => c.ExpandedChanged, _ => { })).Instance,
        [typeof(LyraHtmlEditor)] = context => context.Render<LyraHtmlEditor>(p => p.Add(c => c.ValueExpression, () => bound.Text)).Instance,
        [typeof(LyraInkCanvas)] = context => context.Render<LyraInkCanvas>().Instance,
        [typeof(LyraKanban<>)] = context => context.Render<LyraKanban<string>>(p => p.Add(c => c.Columns, [new LyraKanbanColumn("a", "A")])
            .Add(c => c.Items, ["un"]).Add(c => c.ColumnOf, _ => "a").Add(c => c.CardTemplate, item => builder => builder.AddContent(0, item))).Instance,
        [typeof(LyraLogViewer)] = context => context.Render<LyraLogViewer>(p => p.Add(c => c.Lines, [new LyraLogLine("ligne", LyraLogLevel.Information)])).Instance,
        [typeof(LyraMailTemplateEditor)] = context => context.Render<LyraMailTemplateEditor>().Instance,
        [typeof(LyraMain)] = context => context.Render<LyraMain>(p => p.Add(c => c.Scrollable, true).Add(c => c.AutoHideScrollbar, true)).Instance,
        [typeof(LyraMap)] = context => context.Render<LyraMap>().Instance,
        [typeof(LyraMarkdownExportButton<>)] = context => Clicked(context.Render<LyraMarkdownExportButton<int>>(p => p.Add(c => c.Export, () => new LyraTableExport<int>
        {
            Title = "Titre",
            Columns = [new("Id", _ => "1")],
            LoadPage = _ => Task.FromResult(new LyraDataGridResult<int>([1], 1))
        }))),
        [typeof(LyraMediaTile)] = context => context.Render<LyraMediaTile>(p => p.Add(c => c.Stream, new RecordingModule())).Instance,
        [typeof(LyraMindMap)] = context => context.Render<LyraMindMap>(p => p.Add(c => c.Document, MindMapComponentTests.Sample())).Instance,
        [typeof(LyraMultiSelect<>)] = context => context.Render<LyraMultiSelect<string>>(p => p.Add(c => c.ValueExpression, () => bound.Texts).Add(c => c.Options, Options)).Instance,
        [typeof(LyraNewVersionBanner)] = context => context.Render<LyraNewVersionBanner>(p => p.Add(c => c.CurrentVersion, "1.0.0").Add(c => c.VersionUrl, "version.json")).Instance,
        [typeof(LyraNumeric<>)] = context => context.Render<LyraNumeric<int>>(p => p.Add(c => c.ValueExpression, () => bound.Number).Add(c => c.SelectOnFocus, true)).Instance,
        [typeof(LyraOverflowMenu)] = context => context.Render<LyraOverflowMenu>(p => p.Add(c => c.Open, true)).Instance,
        [typeof(LyraPageHeader)] = context => context.Render<LyraPageHeader>().Instance,
        [typeof(LyraPassword)] = context => context.Render<LyraPassword>(p => p.Add(c => c.ValueExpression, () => bound.Text).Add(c => c.SelectOnFocus, true)).Instance,
        [typeof(LyraPopover)] = context => context.Render<LyraPopover>(p => p.Add(c => c.Open, true)).Instance,
        [typeof(LyraProfileMenu)] = context => context.Render<LyraProfileMenu>(p => p.Add(c => c.Open, true)).Instance,
        [typeof(LyraRangeNavigator)] = GraduatedNavigator,
        [typeof(LyraScheduler)] = context => context.Render<LyraScheduler>(p => p.Add(c => c.OnAppointmentMove, _ => { })).Instance,
        [typeof(LyraSelectBar<>)] = context => context.Render<LyraSelectBar<string>>(p => p.Add(c => c.ValueExpression, () => bound.Text).Add(c => c.Options, Options)).Instance,
        [typeof(LyraSidebar)] = context => context.Render<LyraSidebar>().Instance,
        [typeof(LyraSortableList<>)] = context => context.Render<LyraSortableList<string>>(p => p.Add(c => c.Items, ["un"])
            .Add(c => c.ItemTemplate, item => builder => builder.AddContent(0, item))).Instance,
        [typeof(LyraSplitButton)] = context => context.Render<LyraSplitButton>(p => p.Add(c => c.Open, true)).Instance,
        [typeof(LyraSpreadsheet)] = context => context.Render<LyraSpreadsheet>(p => p.Add(c => c.Value, LyraSpreadsheetData.Create(2, 2))).Instance,
        [typeof(LyraStack)] = context => context.Render<LyraStack>(p => p.Add(c => c.Overflow, LyraStackOverflow.Scroll)).Instance,
        [typeof(LyraStatTile)] = context => context.Render<LyraStatTile>(p => p.Add(c => c.Title, "Titre")).Instance,
        [typeof(LyraSubMenu)] = context => Clicked(context.Render<LyraSubMenu>(p => p.Add(c => c.Label, "Menu"))),
        [typeof(LyraSystemJournalPage)] = context => context.Render<LyraSystemJournalPage>(p => p.Add(c => c.Source, new Journal.JournalTestSource())).Instance,
        [typeof(LyraTabs)] = context => context.Render<LyraTabs>().Instance,
        [typeof(LyraTemplateForm<>)] = context => SubmittedInvalid(context),
        [typeof(LyraTextArea)] = context => context.Render<LyraTextArea>(p => p.Add(c => c.ValueExpression, () => bound.Text).Add(c => c.SelectOnFocus, true)).Instance,
        [typeof(LyraTextBox)] = context => context.Render<LyraTextBox>(p => p.Add(c => c.ValueExpression, () => bound.Text).Add(c => c.SelectOnFocus, true)).Instance,
        [typeof(LyraThemeScope)] = context => context.Render<LyraThemeScope>().Instance,
        [typeof(LyraTileGrid)] = context => context.Render<LyraTileGrid>(p => p.Add(c => c.MinColumnWidth, "200px")).Instance,
        [typeof(LyraTitleTooltips)] = context => context.Render<LyraTitleTooltips>().Instance,
        [typeof(LyraTree<>)] = context => context.Render<LyraTree<int>>(p => p.Add(c => c.AllowDragDrop, true)).Instance,
        [typeof(LyraWizard)] = context => context.Render<LyraWizard>(p => p.Add(c => c.BodyHeight, "200px")).Instance,
    };

    private static TComponent Clicked<TComponent>(IRenderedComponent<TComponent> component) where TComponent : IComponent
    {
        component.Find("button").Click();
        return component.Instance;
    }

    private static LyraCodeViewer Copied(IRenderedComponent<LyraCodeViewer> viewer)
    {
        _ = viewer.InvokeAsync(viewer.Instance.CopyAsync);
        return viewer.Instance;
    }

    /// <summary>A navigator has graduations to measure only under a chart with categories.</summary>
    private static LyraRangeNavigator GraduatedNavigator(BunitContext context) => context.Render<LyraChart>(p => p
        .Add(c => c.ChildContent, builder =>
        {
            builder.OpenComponent<LyraCategoryAxis>(0);
            builder.AddComponentParameter(1, nameof(LyraCategoryAxis.Labels), (string[])["a", "b", "c"]);
            builder.CloseComponent();
        })
        .Add(c => c.FooterContent, builder =>
        {
            builder.OpenComponent<LyraRangeNavigator>(0);
            builder.CloseComponent();
        })).FindComponent<LyraRangeNavigator>().Instance;

    private sealed class RequiredModel
    {
        [System.ComponentModel.DataAnnotations.Required]
        public string? Name { get; set; }
    }

    /// <summary>A form loads its script to focus the first invalid field.</summary>
    private static LyraTemplateForm<RequiredModel> SubmittedInvalid(BunitContext context)
    {
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var form = context.Render<LyraTemplateForm<RequiredModel>>(p => p.Add(c => c.Model, new RequiredModel())
            .Add(c => c.ChildContent, (RenderFragment<Microsoft.AspNetCore.Components.Forms.EditContext>)(_ => builder =>
            {
                builder.OpenComponent<Microsoft.AspNetCore.Components.Forms.DataAnnotationsValidator>(0);
                builder.CloseComponent();
            })));
        form.Find("form").Submit();
        return form.Instance;
    }

    /// <summary>One limit, with room for a busy machine; a disposal that chains two limited releases takes twice the limit.</summary>
    private static readonly TimeSpan WholeDisposal = ScriptCall.ReleaseLimit * 1.75;

    [Fact]
    public async Task EveryComponentThatHoldsAScript_IsDisposedWithinOneLimit_WhenThePageNeverAnswersItsRelease()
    {
        var outcomes = await Task.WhenAll(Holders.Select(holder => DisposedOnASilentPageAsync(holder.Key, holder.Value)));

        var wrong = outcomes.OfType<string>().ToList();
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    /// <summary>Null when the disposal ended within one limit although the page kept at least one of its calls; otherwise what went wrong.</summary>
    private static async Task<string?> DisposedOnASilentPageAsync(Type type, Func<BunitContext, IAsyncDisposable> draw)
    {
        await using var context = new HolderContext();
        var page = new SilentPage();
        context.Services.AddSingleton<IJSRuntime>(page);
        IAsyncDisposable component;
        try
        {
            component = draw(context);
        }
        catch (Exception exception)
        {
            return $"{type.Name}: not drawn ({exception.GetType().Name}: {exception.Message})";
        }

        page.GoSilent();
        try
        {
            var disposal = Stopwatch.StartNew();
            await component.DisposeAsync().AsTask().WaitAsync(Patience, Token);
            Xunit.TestContext.Current.TestOutputHelper?.WriteLine($"{type.Name}: disposed after {disposal.Elapsed.TotalSeconds:0.00} s");
            if (disposal.Elapsed >= WholeDisposal)
            {
                return $"{type.Name}: disposed after {disposal.Elapsed.TotalSeconds:0.00} s";
            }

            return page.Pending > 0 ? null : $"{type.Name}: asked nothing of the page";
        }
        catch (TimeoutException)
        {
            return $"{type.Name}: still waiting for the page";
        }
        finally
        {
            page.AnswerAll();
        }
    }

    [Fact]
    public void TheListAbove_NamesEveryComponentWithAnAsynchronousDisposal()
    {
        // These two hold a load to cancel, and no script.
        Type[] withoutScript = [typeof(LyraTreeItem<>), typeof(LyraUpload)];
        var disposable = typeof(LyraDataGrid<>).Assembly.GetExportedTypes()
            .Where(type => type is { IsAbstract: false, IsClass: true } && typeof(IComponent).IsAssignableFrom(type) && typeof(IAsyncDisposable).IsAssignableFrom(type));

        Assert.Equal(
            Holders.Keys.Concat(withoutScript).Select(type => type.Name).Order(StringComparer.Ordinal),
            disposable.Select(type => type.Name).Order(StringComparer.Ordinal));
    }

    private sealed class HolderContext : LyraBunitContext;
}
