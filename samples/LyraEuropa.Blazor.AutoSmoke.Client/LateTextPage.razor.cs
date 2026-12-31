using System.Linq.Expressions;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace LyraEuropa.Blazor.AutoSmoke.Client;

/// <summary>
/// The page eng/Test-LateTextProbe.mjs types in: two records, one editor for the one the address names, and the
/// ways a host binds it. The probe leaves, locks, removes or saves while the last keys are still in the script of the
/// editor, and reads in which record they ended and how many times they were given.
/// </summary>
public partial class LateTextPage
{
    private Entry _first = new("");
    private Entry _second = new("");
    private string _text = "";
    private string? _shownRun;
    private bool _readOnly;
    private bool _disabled;
    private bool _removed;
    private DynamicComponent? _editor;
    private int _shownId;
    private int _mounts;
    private int _writes;
    private int _beats;
    private string? _saved;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    /// <summary>server or webassembly: read by the application page, which gives this page its render mode.</summary>
    [Parameter]
    public string Host { get; set; } = "";

    /// <summary>visual, source, code, diff or mail.</summary>
    [Parameter]
    public string Editor { get; set; } = "";

    /// <summary>
    /// page (a member of this page), current (<c>Current.Text</c>), captured (<c>edited.Text</c>) or throws (the same, with a
    /// callback that refuses the last words).
    /// </summary>
    [Parameter]
    public string Binding { get; set; } = "";

    [Parameter]
    public int Id { get; set; }

    /// <summary>Starts again with new records and an open editor when it changes.</summary>
    [SupplyParameterFromQuery]
    public string? Run { get; set; }

    /// <summary>Gives both records the same text.</summary>
    [SupplyParameterFromQuery]
    public bool Same { get; set; }

    /// <summary>Shows the record 1 without an editor.</summary>
    [SupplyParameterFromQuery]
    public bool Reading { get; set; }

    /// <summary>Keeps the same editor from one record to the next, without a key.</summary>
    [SupplyParameterFromQuery]
    public bool Kept { get; set; }

    private Entry Current => _shownId == 1 ? _first : _second;

    private bool ShowsEditor => !_removed && !(Reading && _shownId == 1);

    private string Shown => $"{Run}/{Editor}/{Binding}/{Id}";

    private Type EditorType => Editor switch
    {
        "code" => typeof(LyraCodeEditor),
        "diff" => typeof(LyraDiffViewer),
        "mail" => typeof(LyraMailTemplateEditor),
        _ => typeof(LyraHtmlEditor)
    };

    protected override void OnParametersSet()
    {
        if (_shownRun != Run)
        {
            _shownRun = Run;
            (_first, _second) = (new(TextOf(Same ? "two" : "one")), new(TextOf("two")));
            (_readOnly, _disabled, _removed) = (false, false, false);
            (_writes, _saved) = (0, null);
        }

        Open(Id);
    }

    private void Open(int id)
    {
        _shownId = id;
        _text = Current.Text;
    }

    private string TextOf(string word) => Editor is "code" or "diff" ? word : $"<p>{word}</p>";

    private Dictionary<string, object> ParametersFor(Entry edited)
    {
        (string text, Expression<Func<string>> field, Action<string> write) = Binding switch
        {
            "page" => (_text, () => _text, value => Current.Text = _text = value),
            "current" => (Current.Text, () => Current.Text, value => Current.Text = value),
            _ => (edited.Text, (Expression<Func<string>>)(() => edited.Text), (Action<string>)(value => edited.Text = value))
        };
        var name = Editor == "diff" ? "Modified" : "Value";
        var parameters = new Dictionary<string, object>
        {
            [name] = text,
            [name + "Changed"] = EventCallback.Factory.Create<string>(this, value =>
            {
                var last = value.Contains("twoabc", StringComparison.Ordinal);
                if (last && Binding == "throws")
                {
                    throw new InvalidOperationException("the record of the page is gone");
                }

                _writes += last ? 1 : 0;
                write(value);
            }),
            [name + "Expression"] = field,
            ["ReadOnly"] = _readOnly,
            ["Disabled"] = _disabled
        };
        if (Editor == "source")
        {
            parameters["Mode"] = LyraHtmlEditorMode.Source;
        }

        return parameters;
    }

    // An input event of a field, raised by the probe: no press nor key of the reader comes with it.
    private async Task ActAsync(ChangeEventArgs args)
    {
        switch (args.Value as string)
        {
            case "read-only":
                _readOnly = true;
                break;
            case "disable":
                _disabled = true;
                break;
            case "remove":
                _removed = true;
                break;
            case "navigate":
                Navigation.NavigateTo(Navigation.Uri.Replace("/2?", "/1?", StringComparison.Ordinal));
                break;
            case "next":
                Open(1);
                break;
            case "mount-again":
                _mounts++;
                break;
            case "commit-mount-again":
                await CommitAsync();
                _mounts++;
                break;
            case "beat":
                _beats++;
                break;
            case "lock-remove":
                _readOnly = true;
                await Task.Yield();
                _removed = true;
                break;
        }
    }

    private Task CommitAsync() => _editor?.Instance switch
    {
        LyraHtmlEditor html => html.CommitDomAsync(),
        LyraMailTemplateEditor mail => mail.CommitDomAsync(),
        LyraCodeEditor code => code.CommitDomAsync(),
        LyraDiffViewer diff => diff.CommitDomAsync(),
        _ => Task.CompletedTask
    };

    private void SaveOnShortcut(KeyboardEventArgs args)
    {
        if (args is { CtrlKey: true, Key: "s" })
        {
            _saved = Current.Text;
        }
    }

    private sealed class Entry(string text)
    {
        public string Text { get; set; } = text;
    }
}
