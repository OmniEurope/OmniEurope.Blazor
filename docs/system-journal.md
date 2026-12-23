# System journal page

A ready-made page that reads the logs of an application: the lines, those the exclusion rules filter out, the detail of
a line, the rules, the download of a file, the export of the lines and the purge of the old files. **It works with any
source**: the page asks an interface defined here, `ILyraJournalSource`, and the application writes the link to its own
logs. **LyraEuropa.Diagnostics is the package to use with it** when the application has no log service yet: the adapter
below reads its JSON API. Neither package references the other.

Everything of the page is in the namespace `LyraEuropa.Blazor.Components.Journal`:

```razor
@using LyraEuropa.Blazor.Components.Journal
```

## Put it in an application

1. **Declare the page.** The component has no route and **protects nothing by itself**: the address and the
   authorization are the ones of your page.

   ```razor
   @page "/admin/logs"
   @attribute [Authorize(Policy = "Admin")]
   @using LyraEuropa.Blazor.Components.Journal
   @inject ILyraJournalSource Source

   <LyraSystemJournalPage Source="@Source" StateKey="admin-logs" />
   ```

   The authorization of a page only hides it. The service behind the source must check the rights again on every call,
   as the JSON API of LyraEuropa.Diagnostics does with the policy it is mapped with.

2. **Give it a source.** In a WebAssembly front, copy the adapter below and register it over a client whose base address
   is the API, with a trailing slash:

   ```csharp
   builder.Services.AddScoped<ILyraJournalSource>(_ => new DiagnosticsJournalSource(
       new HttpClient { BaseAddress = new Uri(new Uri(builder.HostEnvironment.BaseAddress), "api/logs/") }));
   ```

   On the server: `builder.Services.AddLyraLogs();` and `app.MapLyraLogsApi("Admin");`. In Blazor Server the component
   runs in the server process, where a call to the API would not carry the cookies of the reader: implement
   `ILyraJournalSource` on your own services instead.

3. **Draw the dialogs.** The page opens its dialogs and notifications through `LyraOverlayService`: the layout holds a
   `LyraComponentsHost`, as for every dialog of the library. The texts follow the culture of the application in every
   language of the library, and an application replaces them like any other ([localization.md](localization.md), keys
   `Journal…`).

The page fills the height its container gives it, and keeps at least twenty rem of lines.

## `LyraSystemJournalPage`

| Parameter | Default | Effect |
|---|---|---|
| `Source` | required | Where the lines come from. Another source starts the page over (see [Another source](#another-source)). |
| `Title` | "System logs", localized | Title of the page. |
| `Subtitle` | none | Line of explanation of the header, the one of `LyraPageHeader`: on the second line of the header, or under it when the application gives the header a breadcrumb to show there ([page-components.md](page-components.md)). |
| `Period` | 72 hours | How far back the page starts; null for the whole journal. The reader changes the period freely. |
| `InitialText` | none | Text the page starts by searching for, for a link that leads to the lines of one thing (`?search=corr-42`). Another value given later replaces what the reader typed. The source decides where it looks for it. |
| `TimeZone` | zone of the machine that runs the component | Zone the times are shown and typed in. In Blazor Server that machine is the server: give the zone of the reader. |
| `Excluded`, `ExcludedChanged` | the journal | The tab shown, to keep it in the address: `@bind-Excluded`. |
| `StateKey` | see below | Key under which the columns, sorts and filters of the grid are kept ([preferences.md](preferences.md)). |
| `ActionsContent` | none | What the host adds to the header, before the actions of the page. |
| `RulesContent` | none | What the host adds above the rules, in their dialog. |

Without a `StateKey` nothing is kept, unless the application sets `LyraPreferencesOptions.PersistGridState`: the state of
every grid is then kept, this one under a key drawn from the address of the page and its columns. Give a `StateKey` of your
own when the page is shown at several addresses.

- **Tabs** "Journal" and "Filtered out", with their counts, when the source has rules.
- **Filters**: file, level, start and end, text. The columns sort and filter on the source, never on the loaded rows
  only; a column the source does not sort or filter offers nothing.
- **Row actions**: view the line in full and, in its "⋮" menu, copy its message or its correlation ID and exclude the
  lines like this one, which proposes a rule made of the message up to its first colon.
- **Menu**: export of the lines, exclusion rules, purge of the old files. The export hands over every line the filters
  keep, as the source writes them, never the loaded rows only. The purge asks for a number of days and says how many files
  and bytes go before its button can be used.
- **Done to the end**: a change of the rules and a confirmed purge are never cancelled by the page, and end on the source
  they were asked on. What applied is told in a notification, even when the reader closed the rules, left the page or saw
  another source open meanwhile. A change of the rules that is refused is told in the rules when they still show the form
  it came from, in a notification otherwise; a refused purge always in a notification.
- **Said, never hidden**: a part of the log that was not read, the files or lines that could not be, rules that cannot be
  read (nothing is filtered out then), a source that does not answer, with a button to retry.
- **A line stays itself**: the menu open on a line and the focus on one of its buttons stay with that line when new ones come
  in, and what the reader chooses is done to it. When the line goes, filtered out by the rule just added, purged or out of
  the window, its menu closes and the focus goes to the nearest line in view (once it has loaded, after a long scroll), or to the box of the lines when none is left.

### Live updates

New lines come in by themselves. The page asks `GetVersionAsync`, and reads the lines again only when the version
changed; without a version it reads them at each turn. A turn starts when the source signals a change (`WatchAsync`) or,
for a source without a signal, every `FollowInterval`. Both run in `LyraLoadingState.Background()`: the loading bar never
shows, the rows stay on screen while the new ones are fetched, and the selected filters, the scroll position and an open
dialog do not move.

At the top of the grid the new lines come in, marked for four seconds. Further down they would push away what is being
read: they are counted in a button "New lines: 3", which goes back to the top. A turn that fails keeps the lines on screen
and says "Live updates interrupted" until one succeeds. Nothing is asked while the reader paused the updates, while the
browser tab is hidden, or once the page is left.

### Another source

The page passes no organization and no tenant: when the reader may choose one, each has its own source, and the choice goes
in the two contents of the host.

```razor
<LyraSystemJournalPage Source="@_source">
    <ActionsContent>
        <LyraDropDown TValue="string" Value="@_organization" ValueChanged="ChooseAsync" Options="@_organizations" aria-label="Organization" />
    </ActionsContent>
</LyraSystemJournalPage>
```

`RulesContent` takes the same choice to the dialog of the rules, which follows the source while it is open.

A new source starts the page over: from the top, live, with the filters of a page just opened (`Period`, `InitialText`,
`Excluded`), its own capabilities and files. What the previous one still had to answer is dropped, but not what the reader
had asked it to do: a rule being added, a deletion or a purge confirmed only now, a download or an export goes on with the
source it was asked on, and leaves the lines, the rules and the form of the new one alone. Only the columns, sorts and
column filters kept under the `StateKey` come back. The page compares the objects: keep one source per choice in a field,
since a new object at each render would start the page over each time.

## The parts

`LyraJournalRules` is the content of the dialog of the rules, usable on a settings page: `Source`, `Capabilities` (what the
source declares: rules changed in place, category compared as a part or whole, longest texts), `InitialPattern`, the text
the form opens with, and `OnChanged`, raised once a change applies. It counts the lines a rule would match while it is
typed, and confirms a deletion. Another `Source` starts it over, the text being typed included; a change asked before ends
on the source it was asked on, is told in a notification and raises the `OnChanged` given with that source. It needs the
`LyraComponentsHost` too, for the confirmation and the notifications.

`LyraJournalEntryView` is a line in full: `Entry` and `TimeZone`. It copies the line as text and as Markdown.

## The source

`ILyraJournalSource` has three members to write, `GetCapabilitiesAsync`, `GetFilesAsync` and `ReadAsync`. The others
have a default: no version, no signal, and a refusal for the rules, the purge, the download and the export. Declare in
`LyraJournalCapabilities` what the source really offers: what it does not declare is not shown.

| `LyraJournalCapabilities` | Default | Meaning |
|---|---|---|
| `Rules` | `false` | Exclusion rules: the second tab, the row action and the dialog. |
| `RuleEditing` | `false` | A rule can be changed in place. |
| `NewRuleMatch` | `Contains` | How the category of a new rule is compared (`LyraJournalRuleMatch`). |
| `Download`, `Purge` | `false` | Download of the chosen file, purge of the old ones. |
| `Export` | `false` | Every line the filters keep, as a file (`ExportAsync`, which gives a `LyraJournalExport`). |
| `SortFields`, `FilterFields` | none | Columns (`LyraJournalField`) the source sorts and filters. |
| `MaxTextLength` | 200 | Longest searched text. |
| `MaxRulePatternLength`, `MaxRuleCategoryLength` | 1000, 1000 | Longest text and longest category of a rule. |
| `RetentionDays` | none | Days the purge proposes, 30 otherwise. |
| `FollowInterval` | 5 seconds | Time between two turns without a signal. |

- A line (`LyraJournalEntry`) is identified by its file and its sequence, never by its position: the sequence must not
  change when lines are added.
- `ReadAsync` receives instants in UTC and, in `LyraJournalFilter`, dates as `yyyy-MM-ddTHH:mm:ssZ`, levels by the name of
  `LyraLogLevel`, and several values joined as `LyraDataGridFilterValues` does.
- `ReadAt` of the answer (`LyraJournalAnswer`) is the instant of the reading: the page gives it back as `To` for the next
  blocks, so that a line written meanwhile shifts none of them.
- A refusal is a `LyraJournalException` with a `LyraJournalError`, which the page tells in the language of the reader. Its
  message goes to the log only. Any other exception reads as a service that does not answer.
- `WatchAsync` receives a delegate to call, from any thread, when lines may have been added (a SignalR message for
  instance), and returns what stops it. From then on the page no longer asks by itself: **call the delegate once more when a
  lost connection is back** (`HubConnection.Reconnected`), or the lines written meanwhile stay unseen until the next
  signal.
- **Calls overlap.** The page reads several blocks at once, asks for the version while lines are being read, and does not
  wait for an answer it no longer needs. An `HttpClient` bears it; a `DbContext` does not. In Blazor Server a scoped
  `DbContext` lives as long as the circuit and is shared by everything in it: take one per call from an
  `IDbContextFactory<TContext>`.
- **Cancellation.** The token is cancelled when the answer is no longer wanted. Whatever comes after is dropped: an
  `OperationCanceledException`, a failure that wraps it, a late answer. A source may ignore the token, it only works for
  nothing. Changes of the rules and purges receive a token that is never cancelled.
- `ExportAsync` receives the filters and the sort on screen; the block (`Page`, `PageSize`) means nothing there. Read the
  whole answer again, by blocks if need be, and give a stream that is written as it is read when the journal is large.

## Adapter for LyraEuropa.Diagnostics

This is `samples/Shared/DiagnosticsJournalSource.cs`, complete. The tests of the library compile it and replay it against
recorded answers of the real API. It sends `categoryMatch=contains` for a rule on a category, so that "Orders" covers
"Shop.Orders"; without it the API compares the whole category. Every write carries the antiforgery token the API asks for.

The API has no route that exports the filtered lines, only the download of a whole file: the adapter does not declare
`Export`, and the page does not offer it.

```csharp
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;

namespace LyraEuropa.Blazor.Samples;

/// <summary>
/// The link between <c>LyraSystemJournalPage</c> and the JSON API of LyraEuropa.Diagnostics
/// (<c>app.MapLyraLogsApi("Admin")</c>). Copy it into your application: neither package knows the other.
/// </summary>
/// <param name="http">
/// A client whose base address is the one of the API, ending with a slash (<c>https://example.org/api/logs/</c>), and
/// which keeps the cookies: a write sends back the one of the antiforgery token.
/// </param>
public sealed class DiagnosticsJournalSource(HttpClient http) : ILyraJournalSource
{
    // The API names two levels otherwise.
    private static readonly Dictionary<LyraLogLevel, string> LevelNames = new()
    {
        [LyraLogLevel.Trace] = "Verbose",
        [LyraLogLevel.Debug] = "Debug",
        [LyraLogLevel.Information] = "Information",
        [LyraLogLevel.Warning] = "Warning",
        [LyraLogLevel.Error] = "Error",
        [LyraLogLevel.Critical] = "Fatal"
    };

    private static readonly Dictionary<LyraDataGridFilterOperator, string> OperatorNames = new()
    {
        [LyraDataGridFilterOperator.Contains] = "contains",
        [LyraDataGridFilterOperator.DoesNotContain] = "doesNotContain",
        [LyraDataGridFilterOperator.Equals] = "equals",
        [LyraDataGridFilterOperator.NotEquals] = "notEquals",
        [LyraDataGridFilterOperator.StartsWith] = "startsWith",
        [LyraDataGridFilterOperator.EndsWith] = "endsWith",
        [LyraDataGridFilterOperator.GreaterThan] = "greaterThan",
        [LyraDataGridFilterOperator.GreaterThanOrEquals] = "greaterThanOrEqual",
        [LyraDataGridFilterOperator.LessThan] = "lessThan",
        [LyraDataGridFilterOperator.LessThanOrEquals] = "lessThanOrEqual",
        [LyraDataGridFilterOperator.IsNull] = "isNull",
        [LyraDataGridFilterOperator.IsNotNull] = "isNotNull",
        [LyraDataGridFilterOperator.IsEmpty] = "isEmpty",
        [LyraDataGridFilterOperator.IsNotEmpty] = "isNotEmpty",
        [LyraDataGridFilterOperator.In] = "in",
        [LyraDataGridFilterOperator.NotIn] = "notIn"
    };

    public async Task<LyraJournalCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken)
    {
        var offered = await GetAsync<Capabilities>("capabilities", cancellationToken);
        return new LyraJournalCapabilities
        {
            Rules = offered.Rules,
            RuleEditing = offered.RuleEditing,
            // "Orders" then covers "Shop.Orders". A host with a rule store of its own may only know "exact".
            NewRuleMatch = offered.CategoryMatches.Contains("contains") ? LyraJournalRuleMatch.Contains : LyraJournalRuleMatch.Exact,
            Download = offered.Download,
            Purge = offered.Purge,
            SortFields = Fields(offered.SortFields),
            FilterFields = Fields(offered.Filters.Select(filter => filter.Field)),
            MaxTextLength = offered.MaxTextLength,
            // The API has one limit for both texts, and no route for an export: Export stays off.
            MaxRulePatternLength = offered.MaxRuleLength,
            MaxRuleCategoryLength = offered.MaxRuleLength,
            RetentionDays = offered.RetentionDays,
            FollowInterval = TimeSpan.FromSeconds(offered.FollowSeconds)
        };
    }

    public async Task<IReadOnlyList<LyraJournalFile>> GetFilesAsync(CancellationToken cancellationToken) =>
        await GetAsync<LyraJournalFile[]>("files", cancellationToken);

    public async Task<string?> GetVersionAsync(CancellationToken cancellationToken) =>
        (await GetAsync<VersionAnswer>("version", cancellationToken)).Version;

    public async Task<LyraJournalAnswer> ReadAsync(LyraJournalQuery query, CancellationToken cancellationToken)
    {
        var answer = await GetAsync<Entries>("entries" + Query(Parameters(query)), cancellationToken);
        return new LyraJournalAnswer
        {
            Entries = [.. answer.Items.Select(ToEntry)],
            TotalCount = answer.TotalCount,
            JournalCount = answer.JournalCount,
            ExcludedCount = answer.ExcludedCount,
            FileCount = answer.Files.Length,
            Truncated = answer.Truncated,
            RulesFailed = answer.RulesError is not null,
            Issues = [.. answer.Issues.Select(issue => new LyraJournalIssue(issue.File, issue.Failed, issue.UnreadableCount))],
            Version = answer.Version,
            ReadAt = answer.ReadAt
        };
    }

    public async Task<LyraJournalRuleList> GetRulesAsync(LyraJournalRuleDraft? preview, CancellationToken cancellationToken)
    {
        var answer = await GetAsync<Rules>("rules" + Query(preview is null ? [] : Preview(preview)), cancellationToken);
        return new LyraJournalRuleList(
            [.. answer.Items.Select(rule => new LyraJournalRule(
                rule.Id.ToString(CultureInfo.InvariantCulture),
                new LyraJournalRuleDraft(
                    rule.Pattern,
                    rule.Category,
                    rule.CategoryMatch == "contains" ? LyraJournalRuleMatch.Contains : LyraJournalRuleMatch.Exact,
                    rule.Enabled),
                rule.MatchCount))],
            answer.Error is not null,
            answer.Truncated,
            answer.PreviewCount);
    }

    public Task AddRuleAsync(LyraJournalRuleDraft rule, CancellationToken cancellationToken) =>
        WriteAsync(HttpMethod.Post, "rules", Body(rule), cancellationToken);

    public Task UpdateRuleAsync(string id, LyraJournalRuleDraft rule, CancellationToken cancellationToken) =>
        WriteAsync(HttpMethod.Put, $"rules/{Uri.EscapeDataString(id)}", Body(rule), cancellationToken);

    public Task SetRuleEnabledAsync(string id, bool enabled, CancellationToken cancellationToken) =>
        WriteAsync(HttpMethod.Put, $"rules/{Uri.EscapeDataString(id)}/enabled", new { enabled }, cancellationToken);

    public Task DeleteRuleAsync(string id, CancellationToken cancellationToken) =>
        WriteAsync(HttpMethod.Delete, $"rules/{Uri.EscapeDataString(id)}", null, cancellationToken);

    public Task<LyraJournalPurgePlan> PreviewPurgeAsync(int days, CancellationToken cancellationToken) =>
        GetAsync<LyraJournalPurgePlan>("purge" + Query([("days", Text(days))]), cancellationToken);

    public async Task<LyraJournalPurgeResult> PurgeAsync(int days, CancellationToken cancellationToken)
    {
        using var response = await SendWriteAsync(HttpMethod.Post, "purge", new { days, confirmed = true }, cancellationToken);
        return await ReadBodyAsync<LyraJournalPurgeResult>(response, cancellationToken);
    }

    public async Task<Stream> OpenFileAsync(string file, CancellationToken cancellationToken)
    {
        // Not disposed here: the stream read by the page owns the answer.
        var response = await http.GetAsync("download" + Query([("file", file)]), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await EnsureAcceptedAsync(response, cancellationToken);
        return await response.Content.ReadAsStreamAsync(cancellationToken);
    }

    private static LyraJournalEntry ToEntry(Entry entry) => new()
    {
        File = entry.File,
        Sequence = entry.Sequence,
        Timestamp = entry.Timestamp,
        Level = LevelNames.First(level => level.Value == entry.Level).Key,
        Message = entry.Message,
        Template = entry.Template,
        Category = entry.Category,
        Exception = entry.Exception,
        CorrelationId = entry.CorrelationId,
        Request = entry.Request,
        Line = entry.Line,
        Properties = entry.Properties,
        ExcludedBy = entry.ExcludedBy?.Pattern
    };

    // The fields the page knows; the API also filters the exception, which has no column.
    private static LyraJournalField[] Fields(IEnumerable<string> names) =>
        [.. Enum.GetValues<LyraJournalField>().Where(field => names.Contains(Name(field)))];

    private static string Name(LyraJournalField field) => field == LyraJournalField.CorrelationId ? "correlationId" : field.ToString().ToLowerInvariant();

    private static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

    private static List<(string Name, string? Value)> Parameters(LyraJournalQuery query)
    {
        List<(string, string?)> parameters =
        [
            ("tab", query.Excluded ? "excluded" : "journal"),
            ("file", query.File),
            ("level", query.Level is { } level ? LevelNames[level] : null),
            ("from", query.From?.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)),
            ("to", query.To?.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)),
            ("text", query.Text),
            ("sortBy", Name(query.SortBy)),
            ("descending", query.Descending ? "true" : "false"),
            ("page", Text(query.Page)),
            ("pageSize", Text(query.PageSize))
        ];
        for (var index = 0; index < query.Filters.Count; index++)
        {
            var filter = query.Filters[index];
            var name = $"filters[{Text(index)}].";
            parameters.Add((name + "field", Name(filter.Field)));
            parameters.Add((name + "operator", OperatorNames[filter.Operator]));
            parameters.Add((name + "value", FilterValue(filter.Field, filter.Operator, filter.Value)));
            if (filter.SecondOperator is { } second)
            {
                parameters.Add((name + "secondOperator", OperatorNames[second]));
                parameters.Add((name + "secondValue", FilterValue(filter.Field, second, filter.SecondValue)));
                parameters.Add((name + "logic", filter.Logic == LyraDataGridLogicalOperator.Or ? "or" : "and"));
            }
        }

        return parameters;
    }

    private static string? FilterValue(LyraJournalField field, LyraDataGridFilterOperator comparison, string? value) => comparison switch
    {
        // These four take no value, and the API refuses one.
        LyraDataGridFilterOperator.IsNull or LyraDataGridFilterOperator.IsNotNull or LyraDataGridFilterOperator.IsEmpty or LyraDataGridFilterOperator.IsNotEmpty => null,
        _ when field == LyraJournalField.Level => LyraDataGridFilterValues.Join(
            LyraDataGridFilterValues.Split(value).Select(name => LevelNames[Enum.Parse<LyraLogLevel>(name)])),
        _ => value
    };

    private static List<(string Name, string? Value)> Preview(LyraJournalRuleDraft rule) =>
        [("pattern", rule.Pattern), ("category", rule.Category), ("categoryMatch", rule.Category is null ? null : Match(rule))];

    private static object Body(LyraJournalRuleDraft rule) => new
    {
        pattern = rule.Pattern,
        category = rule.Category,
        // Said each time: without it the API compares the whole category.
        categoryMatch = rule.Category is null ? null : Match(rule),
        enabled = rule.Enabled
    };

    private static string Match(LyraJournalRuleDraft rule) => rule.CategoryMatch == LyraJournalRuleMatch.Contains ? "contains" : "exact";

    // Escaped whole: a "+" left as it is would reach the API as a space.
    private static string Query(IEnumerable<(string Name, string? Value)> parameters)
    {
        var given = parameters
            .Where(parameter => !string.IsNullOrEmpty(parameter.Value))
            .Select(parameter => $"{Uri.EscapeDataString(parameter.Name)}={Uri.EscapeDataString(parameter.Value!)}")
            .ToArray();
        return given.Length == 0 ? string.Empty : "?" + string.Join('&', given);
    }

    private async Task<T> GetAsync<T>(string address, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(address, cancellationToken);
        await EnsureAcceptedAsync(response, cancellationToken);
        return await ReadBodyAsync<T>(response, cancellationToken);
    }

    private async Task WriteAsync(HttpMethod method, string address, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendWriteAsync(method, address, body, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendWriteAsync(HttpMethod method, string address, object? body, CancellationToken cancellationToken)
    {
        var token = await GetAsync<Antiforgery>("antiforgery", cancellationToken);
        using var request = new HttpRequestMessage(method, address);
        request.Headers.Add(token.HeaderName, token.Token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        var response = await http.SendAsync(request, cancellationToken);
        await EnsureAcceptedAsync(response, cancellationToken);
        return response;
    }

    private static async Task<T> ReadBodyAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync<T>(cancellationToken)
            ?? throw new LyraJournalException(LyraJournalError.Unavailable, "The answer is empty.");

    // A refusal is a problem document whose code says why; a download refused, or the host's own answer, has none.
    private static async Task EnsureAcceptedAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        using (response)
        {
            var code = response.Content.Headers.ContentType?.MediaType == "application/problem+json"
                ? (await ReadBodyAsync<Problem>(response, cancellationToken)).Code
                : null;
            throw new LyraJournalException(
                (response.StatusCode, code) switch
                {
                    (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden, _) => LyraJournalError.Forbidden,
                    (HttpStatusCode.NotFound, _) => LyraJournalError.NotFound,
                    (_, "unsupported") => LyraJournalError.Unsupported,
                    (HttpStatusCode.BadRequest, _) => LyraJournalError.Refused,
                    _ => LyraJournalError.Unavailable
                },
                $"The logs API answered {(int)response.StatusCode} ({code ?? "no code"}).");
        }
    }

    private sealed record Capabilities(
        bool Rules, bool Purge, bool Download, bool RuleEditing, string[] CategoryMatches, string[] SortFields, ColumnFilter[] Filters,
        int MaxTextLength, int MaxRuleLength, int? RetentionDays, int FollowSeconds);

    private sealed record ColumnFilter(string Field);

    private sealed record VersionAnswer(string Version);

    private sealed record Entries(
        [property: System.Text.Json.Serialization.JsonPropertyName("entries")] Entry[] Items,
        int TotalCount, int JournalCount, int ExcludedCount, string[] Files, bool Truncated, string? RulesError, Issue[] Issues, string Version, DateTimeOffset ReadAt);

    private sealed record Entry(
        DateTimeOffset Timestamp, string Level, string Message, string? Template, string? Category, string? Exception, string? CorrelationId,
        string? Request, LyraJournalProperty[] Properties, string File, long? Line, long Sequence, Rule? ExcludedBy);

    private sealed record Issue(string File, bool Failed, int UnreadableCount);

    private sealed record Rules(
        [property: System.Text.Json.Serialization.JsonPropertyName("rules")] Rule[] Items, string? Error, bool Truncated, int? PreviewCount);

    private sealed record Rule(long Id, string Pattern, string? Category, string CategoryMatch, bool Enabled = true, int? MatchCount = null);

    private sealed record Antiforgery(string HeaderName, string Token);

    private sealed record Problem(string? Code);
}
```
