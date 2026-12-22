using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using LyraEuropa.Blazor.Components.Journal;
using LyraEuropa.Blazor.Samples;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>
/// The adapter the documentation shows, against the answers the real JSON API of LyraEuropa.Diagnostics gave to the
/// same calls (<c>Recorded/diagnostics-*.json</c>): it must send each of them again, in the same order, and read each answer.
/// </summary>
public sealed class DiagnosticsJournalSourceTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Fact]
    public Task AHostThatOffersEverything() => ReplayAsync("everything", DiagnosticsJournalScenario.EverythingAsync);

    [Fact]
    public Task AHostWithRulesOfItsOwn() => ReplayAsync("own-rules", DiagnosticsJournalScenario.OwnRulesAsync);

    [Fact]
    public Task AVisitorWhoIsNotSignedIn() => ReplayAsync("anonymous", DiagnosticsJournalScenario.AnonymousAsync);

    // Written from docs/json-api.md of LyraEuropa.Diagnostics and not recorded: a file held by another process cannot be
    // staged on demand.
    [Fact]
    public async Task AFileThatCannotBeOpenedNow_IsAnUnavailableService()
    {
        using var http = Client(new RecordedExchange("GET download?file=shop.clef", false, 503, null, string.Empty));

        var refusal = await Assert.ThrowsAsync<LyraJournalException>(() => new DiagnosticsJournalSource(http).OpenFileAsync("shop.clef", TestContext.Current.CancellationToken));

        Assert.Equal(LyraJournalError.Unavailable, refusal.Error);
    }

    // Same: 409 when the stored rules cannot be read, 500 when the change could not be written.
    [Theory]
    [InlineData(409)]
    [InlineData(500)]
    public async Task AChangeOfTheRulesThatIsNotSaved_IsNeverTakenForDone(int status)
    {
        using var http = Client(
            new RecordedExchange("GET antiforgery", false, 200, "application/json", """{"headerName":"RequestVerificationToken","token":"zz"}"""),
            new RecordedExchange(
                """POST rules {"pattern":"disk","category":null,"categoryMatch":null,"enabled":true}""",
                true,
                status,
                "application/problem+json",
                $$"""{"title":"zz","status":{{status}},"code":"rules"}"""));

        var refusal = await Assert.ThrowsAsync<LyraJournalException>(() => new DiagnosticsJournalSource(http).AddRuleAsync(new LyraJournalRuleDraft("disk"), TestContext.Current.CancellationToken));

        // Not a conflict, which would tell the reader that this very rule exists.
        Assert.Equal(LyraJournalError.Unavailable, refusal.Error);
    }

    [Fact]
    public void TheDocumentation_ShowsThisVeryAdapter()
    {
        var root = RepositoryRootLocator.Find();
        var code = File.ReadAllText(Path.Combine(root, "samples", "Shared", "DiagnosticsJournalSource.cs")).ReplaceLineEndings("\n").Trim();

        Assert.Contains($"```csharp\n{code}\n```", File.ReadAllText(Path.Combine(root, "docs", "system-journal.md")).ReplaceLineEndings("\n"), StringComparison.Ordinal);
    }

    private static async Task ReplayAsync(string recording, Func<DiagnosticsJournalSource, CancellationToken, Task> scenario)
    {
        var path = Path.Combine(RepositoryRootLocator.Find(), "tests", "LyraEuropa.Blazor.Tests", "Journal", "Recorded", $"diagnostics-{recording}.json");
        var exchanges = new Queue<RecordedExchange>(JsonSerializer.Deserialize<RecordedExchange[]>(await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken), Web)!);
        using var http = Client(exchanges);

        await scenario(new DiagnosticsJournalSource(http), TestContext.Current.CancellationToken);

        Assert.Empty(exchanges);
    }

    private static HttpClient Client(params RecordedExchange[] exchanges) => Client(new Queue<RecordedExchange>(exchanges));

    private static HttpClient Client(Queue<RecordedExchange> exchanges) =>
        new(new Replay(exchanges)) { BaseAddress = new Uri("https://shop.test/api/logs/") };

    private sealed class Replay(Queue<RecordedExchange> exchanges) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            var expected = exchanges.Dequeue();
            Assert.Equal(expected.Request, $"{request.Method} {request.RequestUri!.PathAndQuery["/api/logs/".Length..]} {body}".TrimEnd());
            Assert.Equal(expected.Antiforgery, request.Headers.Contains("RequestVerificationToken"));
            var content = new ByteArrayContent(Encoding.UTF8.GetBytes(expected.Body));
            content.Headers.ContentType = expected.ContentType is null ? null : MediaTypeHeaderValue.Parse(expected.ContentType);
            return new HttpResponseMessage((HttpStatusCode)expected.Status) { Content = content };
        }
    }
}
