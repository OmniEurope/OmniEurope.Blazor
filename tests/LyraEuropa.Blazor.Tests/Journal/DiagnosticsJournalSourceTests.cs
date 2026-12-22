using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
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
        using var http = new HttpClient(new Replay(exchanges)) { BaseAddress = new Uri("https://shop.test/api/logs/") };

        await scenario(new DiagnosticsJournalSource(http), TestContext.Current.CancellationToken);

        Assert.Empty(exchanges);
    }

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
