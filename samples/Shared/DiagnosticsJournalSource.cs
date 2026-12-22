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
