using System.Linq.Expressions;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraMailTemplateEditor"/>: the subject, one button per variable that writes its token where the
/// caret last was (subject or body), and the preview drawn by its script from <see cref="LyraMailRenderer"/>.
/// </summary>
public sealed class MailTemplateEditorTests : LyraBunitContext
{
    /// <summary>The preview is drawn after the Blazor render; a loaded machine may take well over the default second.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static readonly IReadOnlyList<LyraMailVariable> Variables =
    [
        new("client.name", "Nom du client") { SampleValue = "Anne Martin", Description = "Fiche du client" },
        new("file", "Dossier")
    ];

    /// <summary>
    /// A page that saves and then picks another record while it first draws: the editor is there, its body is not drawn yet.
    /// </summary>
    [Fact]
    public void BeforeItsBodyIsDrawn_ItTakesTheRecordThePagePicks_AndHasNothingToCommit()
    {
        SetupSurface();

        var page = Render<FirstDrawPage>();

        Assert.Equal("<p>second</p>", page.FindComponent<LyraHtmlEditor>().Instance.Value);
        Assert.True(page.Instance.Committed?.IsCompletedSuccessfully);
    }

    private sealed class OnStart : ComponentBase
    {
        [Parameter]
        public Action? Run { get; set; }

        protected override void OnInitialized() => Run?.Invoke();
    }

    private sealed class Draft
    {
        public string Body { get; set; } = "";
    }

    private sealed class FirstDrawPage : ComponentBase
    {
        private Draft _draft = new() { Body = "<p>first</p>" };
        private LyraMailTemplateEditor? _editor;

        public Task? Committed { get; private set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<LyraMailTemplateEditor>(0);
            builder.AddAttribute(1, nameof(LyraMailTemplateEditor.Value), _draft.Body);
            builder.AddAttribute(2, nameof(LyraMailTemplateEditor.ValueExpression), (Expression<Func<string?>>)(() => _draft.Body));
            builder.AddComponentReferenceCapture(3, editor => _editor = (LyraMailTemplateEditor)editor);
            builder.CloseComponent();
            builder.OpenComponent<OnStart>(4);
            builder.AddAttribute(5, nameof(OnStart.Run), (Action)(() =>
            {
                Committed = _editor!.CommitDomAsync();
                _draft = new() { Body = "<p>second</p>" };
                StateHasChanged();
            }));
            builder.CloseComponent();
        }
    }

    private BunitJSModuleInterop SetupSurface()
    {
        var module = JSInterop.SetupModule(LyraModules.HtmlEditor);
        module.Setup<string?>("read", _ => true).SetResult(null);
        return module;
    }

    private IRenderedComponent<LyraMailTemplateEditor> RenderEditor(
        List<string?>? bodies = null,
        string? value = "<p>Bonjour {{client.name}}</p>",
        string? subject = "Dossier {{file}}",
        bool showSubject = true,
        bool disabled = false) =>
        Render<LyraMailTemplateEditor>(parameters => parameters
            .Add(component => component.Id, "mail")
            .Add(component => component.Value, value)
            .Add(component => component.ValueChanged, (string? next) => bodies?.Add(next))
            .Add(component => component.Subject, subject)
            .Add(component => component.ShowSubject, showSubject)
            .Add(component => component.Disabled, disabled)
            .Add(component => component.Variables, Variables));

    [Fact]
    public void Renders_TheSubject_OneButtonPerVariable_AndTheTwoTabs()
    {
        SetupSurface();
        var editor = RenderEditor();

        Assert.Equal("Dossier {{file}}", editor.Find("#mail-subject").GetAttribute("value"));
        var buttons = editor.FindAll(".lyra-mail-template-editor__variable");
        Assert.Equal(["Nom du client", "Dossier"], buttons.Select(button => button.TextContent.Trim()));
        Assert.Equal("{{client.name}} : Fiche du client", buttons[0].GetAttribute("title"));
        Assert.Equal("{{file}}", buttons[1].GetAttribute("title"));
        Assert.Equal("Insérer une variable", editor.Find(".lyra-mail-template-editor__variables").GetAttribute("aria-label"));
        Assert.Equal(["Modèle", "Aperçu"], editor.FindAll("[role=tab]").Select(tab => tab.TextContent.Trim()));
        Assert.Single(editor.FindAll(".lyra-html-editor__surface"));
    }

    [Fact]
    public void WithoutShowSubject_TheSubjectFieldIsNotRendered()
    {
        SetupSurface();
        var editor = RenderEditor(showSubject: false);

        Assert.Empty(editor.FindAll("#mail-subject"));
    }

    [Fact]
    public async Task AVariable_IsWrittenAtTheCaretOfTheBody_ByDefault()
    {
        var surface = SetupSurface();
        surface.Setup<string?>("exec", _ => true).SetResult("<p>Bonjour {{client.name}}{{file}}</p>");
        var bodies = new List<string?>();
        var editor = RenderEditor(bodies);

        await editor.FindAll(".lyra-mail-template-editor__variable")[1].ClickAsync(new MouseEventArgs());

        var exec = Assert.Single(surface.Invocations["exec"]);
        Assert.Equal("inserttext", exec.Arguments[1]);
        Assert.Equal("{{file}}", exec.Arguments[2]);
        Assert.Equal(["<p>Bonjour {{client.name}}{{file}}</p>"], bodies);
    }

    private BunitJSModuleInterop SetupPreviewInsertingAtTheCaret()
    {
        var preview = JSInterop.SetupModule(LyraModules.MailPreview);
        preview.Setup<bool>("insertAtCaret", _ => true).SetResult(true);
        return preview;
    }

    [Fact]
    public async Task AVariable_IsWrittenInTheSubject_WhenTheSubjectWasFocusedLast()
    {
        var surface = SetupSurface();
        var preview = SetupPreviewInsertingAtTheCaret();
        var editor = RenderEditor();

        await editor.Find(".lyra-mail-template-editor__subject").TriggerEventAsync("onfocusin", new FocusEventArgs());
        await editor.FindAll(".lyra-mail-template-editor__variable")[0].ClickAsync(new MouseEventArgs());

        var insertion = Assert.Single(preview.Invocations["insertAtCaret"]);
        Assert.Equal(["mail-subject", "{{client.name}}"], insertion.Arguments);
        Assert.Empty(surface.Invocations["exec"]);
    }

    [Fact]
    public async Task AVariable_InTheSourceFace_UsesTheSourceCaretAndItsInputEvent()
    {
        var surface = SetupSurface();
        var preview = SetupPreviewInsertingAtTheCaret();
        var editor = RenderEditor();
        await editor.Find("[data-command=toggle-source]").ClickAsync(new MouseEventArgs());
        var source = editor.Find("textarea");

        await editor.FindAll(".lyra-mail-template-editor__variable")[0].ClickAsync(new MouseEventArgs());

        Assert.Equal([source.Id, "{{client.name}}"], Assert.Single(preview.Invocations["insertAtCaret"]).Arguments);
        Assert.Empty(surface.Invocations["exec"]);
        var bodies = new List<string?>();
        editor.Render(parameters => parameters.Add(component => component.ValueChanged, (string? value) => bodies.Add(value)));
        await source.InputAsync(new ChangeEventArgs { Value = "<p>{{client.name}}</p>" });
        Assert.Equal(["<p>{{client.name}}</p>"], bodies);
    }

    [Fact]
    public async Task TheBody_TakesTheVariablesAgain_OnceFocusedAfterTheSubject()
    {
        var surface = SetupSurface();
        surface.Setup<string?>("exec", _ => true).SetResult("<p>x</p>");
        JSInterop.SetupModule(LyraModules.MailPreview);
        var editor = RenderEditor();

        await editor.Find(".lyra-mail-template-editor__subject").TriggerEventAsync("onfocusin", new FocusEventArgs());
        await editor.Find(".lyra-mail-template-editor__body").TriggerEventAsync("onfocusin", new FocusEventArgs());
        await editor.FindAll(".lyra-mail-template-editor__variable")[0].ClickAsync(new MouseEventArgs());

        Assert.Equal("{{client.name}}", Assert.Single(surface.Invocations["exec"]).Arguments[2]);
    }

    [Fact]
    public async Task ThePreviewTab_DrawsTheRenderedMail_WithTheSampleValues()
    {
        SetupSurface();
        var preview = JSInterop.SetupModule(LyraModules.MailPreview);
        preview.SetupVoid("render", _ => true);
        var editor = RenderEditor();
        Assert.Empty(preview.Invocations["render"]);

        await editor.FindAll("[role=tab]")[1].ClickAsync(new MouseEventArgs());

        var html = (string)Assert.Single(preview.Invocations["render"]).Arguments[1]!;
        Assert.Contains("Bonjour Anne Martin", html, StringComparison.Ordinal);
        // The page's strict CSP refuses a style attribute even in a document parsed apart: the preview carries its looks elsewhere.
        Assert.DoesNotContain(" style=", html, StringComparison.Ordinal);
        Assert.Contains("data-lyra-mail-look=", html, StringComparison.Ordinal);
        Assert.Contains("<title>Dossier [Dossier]</title>", html, StringComparison.Ordinal);
        Assert.Equal("Objet : Dossier [Dossier]", editor.Find(".lyra-mail-template-editor__preview-subject").TextContent);

        // Drawn again only when the mail changes.
        editor.Render();
        Assert.Single(preview.Invocations["render"]);
        editor.Render(parameters => parameters.Add(component => component.Value, "<p>Autre</p>"));
        Assert.Equal(2, preview.Invocations["render"].Count);
    }

    [Fact]
    public void Disabled_DisablesTheVariableButtons()
    {
        SetupSurface();
        var editor = RenderEditor(disabled: true);

        Assert.All(editor.FindAll(".lyra-mail-template-editor__variable"), button => Assert.True(button.HasAttribute("disabled")));
        Assert.True(editor.Find("#mail-subject").HasAttribute("disabled"));
    }

    [Fact]
    public async Task WithoutVariablesOrId_NoButtonRow_AndThePreviewRendersWithoutSubject()
    {
        SetupSurface();
        var preview = JSInterop.SetupModule(LyraModules.MailPreview);
        preview.SetupVoid("render", _ => true);
        var editor = Render<LyraMailTemplateEditor>(parameters => parameters
            .Add(component => component.Value, "<p>Seul</p>")
            .Add(component => component.ShowSubject, false));

        Assert.Empty(editor.FindAll(".lyra-mail-template-editor__variables"));
        await editor.FindAll("[role=tab]")[1].ClickAsync(new MouseEventArgs());

        var html = (string)Assert.Single(preview.Invocations["render"]).Arguments[1]!;
        Assert.Contains("<title></title>", html, StringComparison.Ordinal);
        Assert.Empty(editor.FindAll(".lyra-mail-template-editor__preview-subject"));
    }

    [Fact]
    public void AnEmptyVariableList_DrawsNoButtonRow_AndAnEditorWithoutId_NamesItsSubjectField()
    {
        SetupSurface();
        var editor = Render<LyraMailTemplateEditor>(parameters => parameters
            .Add(component => component.Variables, []));

        Assert.Empty(editor.FindAll(".lyra-mail-template-editor__variables"));
        var subject = editor.Find(".lyra-mail-template-editor__subject input");
        Assert.StartsWith("lyra-mail-template-editor-", subject.Id, StringComparison.Ordinal);
        Assert.EndsWith("-subject", subject.Id, StringComparison.Ordinal);
        Assert.Equal(subject.Id, editor.Find(".lyra-mail-template-editor__subject label").GetAttribute("for"));
    }

    [Fact]
    public async Task TypingTheSubject_RaisesSubjectChanged()
    {
        SetupSurface();
        var subjects = new List<string?>();
        var editor = Render<LyraMailTemplateEditor>(parameters => parameters
            .Add(component => component.Id, "mail")
            .Add(component => component.Subject, "Avant")
            .Add(component => component.SubjectChanged, (string? next) => subjects.Add(next)));

        await editor.Find("#mail-subject").InputAsync(new ChangeEventArgs { Value = "Après {{file}}" });

        editor.WaitForAssertion(() => Assert.Equal(["Après {{file}}"], subjects));
    }

    [Fact]
    public async Task ThePreview_IsDrawnAgain_WhenTheSubjectVariablesOrThemeChange()
    {
        SetupSurface();
        var preview = JSInterop.SetupModule(LyraModules.MailPreview);
        preview.SetupVoid("render", _ => true).SetVoidResult();
        var editor = RenderEditor();
        await editor.FindAll("[role=tab]")[1].ClickAsync(new MouseEventArgs());
        // The preview is drawn after the render, asynchronously: each count is awaited, never read at once.
        editor.WaitForAssertion(() => Assert.Single(preview.Invocations["render"]), Patience);

        editor.Render(parameters => parameters.Add(component => component.Subject, "Autre objet"));
        editor.WaitForAssertion(() => Assert.Equal(2, preview.Invocations["render"].Count), Patience);
        editor.Render(parameters => parameters.Add(component => component.Variables, [new LyraMailVariable("file", "Dossier") { SampleValue = "X-9" }]));
        editor.WaitForAssertion(() => Assert.Equal(3, preview.Invocations["render"].Count), Patience);
        editor.Render(parameters => parameters.Add(component => component.Theme, LyraMailTheme.Default with { Surface = "#fafafa" }));
        editor.WaitForAssertion(() => Assert.Equal(4, preview.Invocations["render"].Count), Patience);
        Assert.Contains("background-color:#fafafa", (string)preview.Invocations["render"][3].Arguments[1]!, StringComparison.Ordinal);

        // Back to the template: nothing is drawn while the preview is hidden. The hidden render is settled
        // by the tab's own markup before the count is read.
        await editor.FindAll("[role=tab]")[0].ClickAsync(new MouseEventArgs());
        editor.Render(parameters => parameters.Add(component => component.Value, "<p>Caché</p>"));
        editor.WaitForAssertion(() => Assert.Equal("true", editor.FindAll("[role=tab]")[0].GetAttribute("aria-selected")), Patience);
        Assert.Equal(4, preview.Invocations["render"].Count);
    }

    [Fact]
    public async Task ALostCircuit_DuringThePreview_IsQuiet_AndTheNextRenderDrawsAgain()
    {
        SetupSurface();
        var preview = JSInterop.SetupModule(LyraModules.MailPreview);
        preview.SetupVoid("render", _ => true).SetException(new JSDisconnectedException("circuit perdu"));
        var editor = RenderEditor();

        await editor.FindAll("[role=tab]")[1].ClickAsync(new MouseEventArgs());
        Assert.Single(preview.Invocations["render"]);

        editor.Render();
        Assert.Equal(2, preview.Invocations["render"].Count);
    }

    [Fact]
    public async Task Disposing_OnALostCircuit_IsQuiet()
    {
        var lost = new ManualJSRuntime { Module = new RecordingModule { DisposeFailure = new JSDisconnectedException("perdu") } };
        Services.AddSingleton<IJSRuntime>(lost);
        var editor = RenderEditor();
        await editor.FindAll("[role=tab]")[1].ClickAsync(new MouseEventArgs());
        Assert.Contains("render", lost.Module.Calls);

        await editor.Instance.DisposeAsync();
        await editor.Instance.DisposeAsync();
    }

    [Fact]
    public async Task Disposing_WithoutThePreviewEverShown_ReleasesNothing()
    {
        SetupSurface();
        var editor = RenderEditor();

        await editor.Instance.DisposeAsync();
    }

    [Fact]
    public void WithoutOnSendTest_ThereIsNoTestButton()
    {
        SetupSurface();
        var editor = RenderEditor();

        Assert.Empty(editor.FindAll(".lyra-mail-template-editor__send-test"));
    }

    [Fact]
    public async Task SendATest_HandsTheMailAsSent_WithTheSampleValues_BusyMeanwhile()
    {
        SetupSurface();
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        LyraMailRenderResult? received = null;
        var editor = Render<LyraMailTemplateEditor>(parameters => parameters
            .Add(component => component.Value, "<p>Bonjour {{client.name}}</p>")
            .Add(component => component.Subject, "Dossier {{file}}")
            .Add(component => component.Variables, Variables)
            .Add(component => component.OnSendTest, (LyraMailRenderResult mail) => { received = mail; return pending.Task; }));

        var button = editor.Find(".lyra-mail-template-editor__send-test");
        Assert.Equal("Envoyer un essai", button.TextContent.Trim());
        var click = button.ClickAsync(new MouseEventArgs());
        editor.WaitForAssertion(() => Assert.Equal("true", editor.Find(".lyra-mail-template-editor__send-test").GetAttribute("aria-busy")));

        Assert.NotNull(received);
        Assert.Contains("Bonjour Anne Martin", received.Html, StringComparison.Ordinal);
        // The mail as a mail client receives it: its looks in style attributes, not in the preview's attribute.
        Assert.Contains(" style=", received.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-lyra-mail-look", received.Html, StringComparison.Ordinal);
        Assert.Equal("Dossier [Dossier]", received.Subject);

        pending.SetResult();
        await click;
        editor.WaitForAssertion(() => Assert.Null(editor.Find(".lyra-mail-template-editor__send-test").GetAttribute("aria-busy")));
    }

    [Fact]
    public async Task AFailedTest_GoesToOnSendTestError_AndTheButtonIsFreed()
    {
        SetupSurface();
        var errors = new List<Exception>();
        var editor = Render<LyraMailTemplateEditor>(parameters => parameters
            .Add(component => component.Value, "<p>x</p>")
            .Add(component => component.OnSendTest, (LyraMailRenderResult _) => throw new InvalidOperationException("serveur de mail absent"))
            .Add(component => component.OnSendTestError, (Exception exception) => errors.Add(exception)));

        await editor.Find(".lyra-mail-template-editor__send-test").ClickAsync(new MouseEventArgs());

        Assert.Equal("serveur de mail absent", Assert.Single(errors).Message);
        Assert.Null(editor.Find(".lyra-mail-template-editor__send-test").GetAttribute("aria-busy"));
    }

    [Fact]
    public async Task AFailedTest_WithoutAnErrorHandler_Propagates()
    {
        SetupSurface();
        var editor = Render<LyraMailTemplateEditor>(parameters => parameters
            .Add(component => component.Value, "<p>x</p>")
            .Add(component => component.OnSendTest, (LyraMailRenderResult _) => throw new InvalidOperationException("serveur de mail absent")));

        await Assert.ThrowsAsync<InvalidOperationException>(() => editor.Find(".lyra-mail-template-editor__send-test").ClickAsync(new MouseEventArgs()));
    }

    [Fact]
    public async Task TheTokensOfTheBody_AreMarked_OnEachVisualSurface_AndReleasedOnDisposal()
    {
        var surface = SetupSurface();
        var preview = JSInterop.SetupModule(LyraModules.MailPreview);
        preview.Setup<int>("attachTokens", _ => true).SetResult(1);
        preview.SetupVoid("detachTokens", _ => true).SetVoidResult();
        var editor = RenderEditor();

        var first = Assert.Single(preview.Invocations["attachTokens"]);
        var firstSurface = (ElementReference)first.Arguments[0]!;

        // The source face has no surface; the visual face coming back is a new one, marked again.
        await editor.Find("[data-command=toggle-source]").ClickAsync(new MouseEventArgs());
        Assert.Single(preview.Invocations["attachTokens"]);
        await editor.Find("[data-command=toggle-source]").ClickAsync(new MouseEventArgs());
        Assert.Equal(2, preview.Invocations["attachTokens"].Count);
        Assert.NotEqual(firstSurface.Id, ((ElementReference)preview.Invocations["attachTokens"][1].Arguments[0]!).Id);

        await editor.Instance.DisposeAsync();
        Assert.Single(preview.Invocations["detachTokens"]);
    }

    [Fact]
    public void AVariableNameATemplateCannotWrite_IsRefused()
    {
        SetupSurface();
        var exception = Assert.Throws<ArgumentException>(() => Render<LyraMailTemplateEditor>(parameters => parameters
            .Add(component => component.Variables, [new LyraMailVariable("1 nom", "Mauvais")])));

        Assert.Contains("1 nom", exception.Message, StringComparison.Ordinal);
    }
}
