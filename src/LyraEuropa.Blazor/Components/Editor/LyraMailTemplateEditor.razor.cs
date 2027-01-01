using System.Text.RegularExpressions;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Writes a mail template: an optional subject, a body edited with <see cref="LyraHtmlEditor"/>, one button
/// per <see cref="LyraMailVariable"/> that writes its <c>{{token}}</c> at the caret of the subject or the
/// body (whichever was last focused), and a preview tab that shows the mail as
/// <see cref="LyraMailRenderer"/> renders it with each variable's <see cref="LyraMailVariable.SampleValue"/>.
/// </summary>
/// <remarks>
/// The template is what the host stores; sending a mail is rendering it on the server with the real values
/// (<see cref="LyraMailRenderer.Render"/>). The preview draws that rendering in a shadow root and gives its
/// styles through the CSSOM, so it shows the mail's own colours under the page's strict CSP. A text variable is
/// inserted at the remembered caret in either face of the body, replacing the selected text.
/// </remarks>
public partial class LyraMailTemplateEditor
{
    private const string TemplateTab = "template";
    private const string PreviewTab = "preview";
    private readonly string _generatedId = $"lyra-mail-template-editor-{Guid.NewGuid():N}";
    private string? _tab = TemplateTab;
    private bool _subjectTarget;
    private LyraHtmlEditor? _editor;
    private ElementReference _preview;
    private IJSObjectReference? _module;
    private bool _disposed;
    private string? _drawn;
    private LyraMailRenderResult? _rendered;
    private (string? Value, string? Subject, IReadOnlyList<LyraMailVariable>? Variables, LyraMailTheme? Theme) _renderedFrom;
    private LyraHtmlEditorMode _mode;
    private ElementReference? _tokenSurface;
    private bool _sending;
    private readonly LateInput _late = new(markup: true);

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    /// <summary>The body template, sanitised HTML with <c>{{variables}}</c>; bind it with <c>@bind-Value</c>.</summary>
    [Parameter]
    public string? Value { get; set; }

    /// <summary>Raised with the body template each time it changes.</summary>
    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    /// <summary>
    /// The field bound to <see cref="Value"/>; <c>@bind-Value</c> gives it. It tells which record a text typed just before
    /// the removal of the editor belongs to: without it, or when it is a member of a component, that text is dropped and a
    /// warning is logged.
    /// </summary>
    [Parameter]
    public Expression<Func<string?>>? ValueExpression { get; set; }

    /// <summary>The subject template, plain text with <c>{{variables}}</c>; bind it with <c>@bind-Subject</c>.</summary>
    [Parameter]
    public string? Subject { get; set; }

    /// <summary>Raised with the subject template each time it changes.</summary>
    [Parameter]
    public EventCallback<string?> SubjectChanged { get; set; }

    /// <summary>Shows the subject field, and the rendered subject above the preview; true by default.</summary>
    [Parameter]
    public bool ShowSubject { get; set; } = true;

    /// <summary>
    /// The variables offered, one button each, in this order. A name must start with a letter and hold only
    /// letters, digits, <c>_</c>, <c>.</c> and <c>-</c>; another throws <see cref="ArgumentException"/>.
    /// </summary>
    [Parameter]
    public IReadOnlyList<LyraMailVariable>? Variables { get; set; }

    /// <summary>
    /// Shows the « Insert a block » group: a banner in each tone (<c>{{#banner tone}}</c>) and, for each variable of kind
    /// <see cref="LyraMailVariableKind.Link"/>, an action button pointing to it (<c>{{#button name}}</c>), each written in a
    /// paragraph of its own, whose text becomes the banner's or the button's; true by default.
    /// </summary>
    [Parameter]
    public bool ShowBlocks { get; set; } = true;

    /// <summary>The colours of the preview, <see cref="LyraMailTheme.Default"/> when null; give the one the mail will be sent with.</summary>
    [Parameter]
    public LyraMailTheme? Theme { get; set; }

    /// <summary>The name of the editor's tabs; the localized "Mail template" when null.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>The commands of the body's toolbar, as <see cref="LyraHtmlEditor.Commands"/>; the editor's default when null.</summary>
    [Parameter]
    public IReadOnlyList<LyraHtmlEditorCommand>? Commands { get; set; }

    /// <summary>The height of the body, in text rows, as <see cref="LyraHtmlEditor.Rows"/>; 12 by default.</summary>
    [Parameter]
    public int Rows { get; set; } = 12;

    /// <summary>Disables the subject, the body and the variable buttons; the preview stays readable.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Lets the template be read and previewed, not changed.</summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>
    /// Shows a « Send a test » button that renders the mail with each variable's <see cref="LyraMailVariable.SampleValue"/>
    /// and hands the <see cref="LyraMailRenderResult"/> to the host, which sends it to whoever checks it in a real mail
    /// client: the package sends nothing. The button stays busy until the returned task completes; without a
    /// handler there is no button.
    /// </summary>
    [Parameter]
    public EventCallback<LyraMailRenderResult> OnSendTest { get; set; }

    /// <summary>
    /// Raised with the exception when <see cref="OnSendTest"/> fails, for the host to say so. Without a handler the
    /// exception propagates to the renderer.
    /// </summary>
    [Parameter]
    public EventCallback<Exception> OnSendTestError { get; set; }

    /// <summary>The tones of a banner, the first one written by the main part of its button.</summary>
    private static readonly string[] BannerTones = ["info", "success", "warning", "danger"];

    private IEnumerable<LyraMailVariable> LinkVariables => (Variables ?? []).Where(variable => variable.Kind == LyraMailVariableKind.Link);

    private string BannerLabel(string tone) => Localize(tone switch
    {
        "success" => "MailTemplateEditorBannerSuccess",
        "warning" => "MailTemplateEditorBannerWarning",
        "danger" => "MailTemplateEditorBannerDanger",
        _ => "MailTemplateEditorBannerInfo",
    });

    private static string ButtonMarker(LyraMailVariable link) => "{{#button " + link.Name + "}}";

    private string SubjectId => $"{Id ?? _generatedId}-subject";

    private string EffectiveLabel => LocalizeOr(Label, "MailTemplateEditorLabel");

    /// <summary>The mail as the preview shows it, rendered again only when the template, subject, variables or theme change.</summary>
    private LyraMailRenderResult Rendered
    {
        get
        {
            var source = (Value, Subject, Variables, Theme);
            if (_rendered is null || source != _renderedFrom)
            {
                // The renderer of the mail, its looks written in the attribute the preview script reads (strict CSP).
                _rendered = RenderSample(MailDocument.PreviewLook);
                _renderedFrom = source;
            }

            return _rendered;
        }
    }

    /// <summary>The mail with each variable's sample value (its label in brackets without one), its looks in <paramref name="lookAttribute"/>.</summary>
    private LyraMailRenderResult RenderSample(string lookAttribute)
    {
        var variables = Variables ?? [];
        string Sample(LyraMailVariable variable) => variable.SampleValue ?? $"[{variable.Label}]";
        return MailDocument.Render(
            Value,
            variables.Where(variable => variable.Kind != LyraMailVariableKind.Block)
                .ToDictionary(variable => variable.Name, variable => (string?)Sample(variable), StringComparer.Ordinal),
            new LyraMailRenderOptions
            {
                Theme = Theme,
                Subject = ShowSubject ? Subject : null,
                Language = CultureInfo.CurrentUICulture.Name,
                Blocks = variables.Where(variable => variable.Kind == LyraMailVariableKind.Block).ToDictionary(
                    variable => variable.Name,
                    variable => (string?)(variable.SampleValue ?? "<p>" + System.Net.WebUtility.HtmlEncode(Sample(variable)) + "</p>"),
                    StringComparer.Ordinal),
            },
            lookAttribute);
    }

    /// <summary>Refuses a variable whose name a template could not write.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (_late.Follow(ValueExpression, Value))
        {
            _editor?.ForgetHistory();
        }

        foreach (var variable in Variables ?? [])
        {
            if (!ValidName.IsMatch(variable.Name))
            {
                throw new ArgumentException(
                    $"The mail variable name '{variable.Name}' must start with a letter and hold only letters, digits, '_', '.' and '-'.",
                    nameof(Variables));
            }
        }
    }

    /// <summary>
    /// Marks the tokens of the body's visual face, attached again to each new surface (after the source face), and
    /// draws the rendered mail in the preview while its tab is shown, again only when it changed.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var outcome = await ScriptCall.RunAsync(async () =>
        {
            await FollowSurfaceAsync();
            await DrawPreviewAsync();
        });
        if (outcome == ScriptCallOutcome.PageGone)
        {
            // A lost circuit may have cut the preview mid-draw: it is drawn again rather than trusted.
            _drawn = null;
        }
    }

    private async Task FollowSurfaceAsync()
    {
        ElementReference? surface = _editor is not null && _mode == LyraHtmlEditorMode.Visual ? _editor.SurfaceElement : null;
        if (surface?.Id == _tokenSurface?.Id)
        {
            return;
        }

        // Marked before the call, as the preview: a render that runs meanwhile does not attach it twice.
        _tokenSurface = surface;
        if (surface is { } attached && await ModuleAsync() is { } module)
        {
            await module.InvokeAsync<int>("attachTokens", attached);
        }
    }

    private async Task DrawPreviewAsync()
    {
        if (_tab != PreviewTab)
        {
            _drawn = null;
            return;
        }

        var html = Rendered.Html;
        if (html == _drawn)
        {
            return;
        }

        // Marked before the call: a render that runs while this one awaits the script does not draw it twice.
        _drawn = html;
        if (await ModuleAsync() is { } module)
        {
            await module.InvokeVoidAsync("render", _preview, html);
        }
    }

    /// <summary>
    /// The preview script, imported once; null once the editor is disposed. An editor disposed while the import was
    /// pending releases the module on arrival rather than keeping one nothing will dispose.
    /// </summary>
    private async Task<IJSObjectReference?> ModuleAsync()
    {
        if (_module is not null)
        {
            return _disposed ? null : _module;
        }

        var module = await LyraScriptModule.ImportAsync(JavaScript, LyraModules.MailPreview, () => _disposed);
        if (module is null)
        {
            return null;
        }

        if (_module is null)
        {
            _module = module;
        }
        else
        {
            // Another render imported it meanwhile: keep that one.
            await module.DisposeAsync();
        }

        return _module;
    }

    // The editor's face, followed so that the surface of its visual face is marked again when it comes back.
    private void HandleModeChanged(LyraHtmlEditorMode mode) => _mode = mode;

    /// <summary>
    /// Renders the mail as it will be sent (style attributes, sample values) and hands it to the host. A second
    /// press while the host works is ignored by the busy button; a failure goes to <see cref="OnSendTestError"/>.
    /// </summary>
    private async Task SendTestAsync()
    {
        _sending = true;
        try
        {
            await OnSendTest.InvokeAsync(RenderSample(MailDocument.MailLook));
        }
        catch (Exception exception) when (OnSendTestError.HasDelegate && exception is not OperationCanceledException)
        {
            await OnSendTestError.InvokeAsync(exception);
        }
        finally
        {
            _sending = false;
        }
    }

    private string VariableTitle(LyraMailVariable variable) =>
        string.IsNullOrWhiteSpace(variable.Description) ? variable.Token : Localize("MailTemplateEditorVariableHint", variable.Token, variable.Description);

    private Task HandleValueChangedAsync(string? value)
    {
        Value = value;
        return ValueChanged.InvokeAsync(value);
    }

    private Task HandleSubjectChangedAsync(string? subject)
    {
        Subject = subject;
        return SubjectChanged.InvokeAsync(subject);
    }

    /// <summary>
    /// Writes the variable's token where the caret last was: in the subject when it was the last field
    /// focused, else in the body, at the caret the editor remembers (its end when it never had one), the preview tab included: every panel stays rendered, so the editor keeps its caret.
    /// </summary>
    private async Task InsertAsync(LyraMailVariable variable)
    {
        // The buttons are disabled with the editor (Disabled, ReadOnly): no press reaches here then.
        if (variable.Kind == LyraMailVariableKind.Block)
        {
            await InsertParagraphAsync(variable.Token);
            return;
        }

        if (_subjectTarget && ShowSubject)
        {
            if (await ModuleAsync() is { } module)
            {
                await module.InvokeAsync<bool>("insertAtCaret", SubjectId, variable.Token);
            }

            return;
        }

        if (_editor is not null)
        {
            if (_mode == LyraHtmlEditorMode.Source)
            {
                if (await ModuleAsync() is { } module)
                {
                    await module.InvokeAsync<bool>("insertAtCaret", _editor.SurfaceId, variable.Token);
                }
            }
            else
            {
                await _editor.InsertTextAsync(variable.Token);
            }
        }
    }

    /// <summary>Writes a banner's marker in a paragraph of its own, where the caret of the body last was.</summary>
    private Task InsertBannerAsync(string tone) => InsertParagraphAsync("{{#banner " + tone + "}} ");

    /// <summary>Writes an action button's marker, pointing to the link variable, in a paragraph of its own.</summary>
    private Task InsertButtonAsync(LyraMailVariable link) => InsertParagraphAsync(ButtonMarker(link) + " ");

    /// <summary>A block always goes in the body (never in the subject), in a paragraph of its own: its text is escaped, a marker being plain text.</summary>
    private async Task InsertParagraphAsync(string text)
    {
        if (_editor is not null)
        {
            await _editor.InsertHtmlAsync("<p>" + System.Net.WebUtility.HtmlEncode(text) + "</p>");
        }
    }

    /// <summary>
    /// Takes in at once what the reader typed in the body and the editor has not reported yet, raised through
    /// <see cref="ValueChanged"/> (<see cref="LyraHtmlEditor.CommitDomAsync"/>): a host that saves, changes the record or
    /// removes the editor by code awaits it first. The subject holds nothing back.
    /// </summary>
    /// <returns>A task that completes once the text is taken in.</returns>
    public Task CommitDomAsync() => _editor is { } editor ? editor.CommitDomAsync() : Task.CompletedTask;

    /// <summary>Stops marking the body's tokens and releases the script module.</summary>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is not null)
        {
            // A lost circuit takes the page with it: there is nothing left to do.
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                if (_tokenSurface is { } surface)
                {
                    await _module.InvokeVoidAsync("detachTokens", surface);
                }

                await _module.DisposeAsync();
            });
        }

        GC.SuppressFinalize(this);
    }

    private static readonly Regex ValidName = new(@"^[A-Za-z][A-Za-z0-9_.\-]*$");
}
