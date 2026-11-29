using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace OmniEurope.Blazor.Showcase.Back.Tests.Integration;

/// <summary>The HTTP surface of the API, end to end over a real PostgreSQL.</summary>
public sealed class PreferencesApiTests(PostgresFixture postgres) : ShowcaseApiTest(postgres)
{
    private static readonly DateTimeOffset Written = new(2026, 10, 27, 9, 30, 0, TimeSpan.Zero);

    private static HttpRequestMessage Message(HttpMethod method, string path, string? visitor, object? body = null)
    {
        var message = new HttpRequestMessage(method, path);
        if (visitor is not null)
        {
            message.Headers.Add(VisitorPreferenceApi.VisitorHeader, visitor);
        }

        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        return message;
    }

    private async Task<HttpResponseMessage> PutAsync(string visitor, string key, string? value, DateTimeOffset updatedAt)
    {
        using var message = Message(HttpMethod.Put, $"{VisitorPreferenceApi.Route}/{key}", visitor, new SaveVisitorPreferenceRequest(value, updatedAt));
        return await Client.SendAsync(message, Token);
    }

    private static async Task<ProblemDetails> ProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var text = await response.Content.ReadAsStringAsync(Token);
        // No stack trace, exception type or SQL ever reaches a client.
        Assert.DoesNotContain("   at ", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Npgsql", text, StringComparison.Ordinal);
        return (await response.Content.ReadFromJsonAsync<ProblemDetails>(Token))!;
    }

    [Fact]
    public async Task Health_LiveAndReady_AreHealthyWithTheDatabase()
    {
        using var live = await Client.GetAsync("/health/live", Token);
        using var ready = await Client.GetAsync("/health/ready", Token);

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        Assert.Equal("Healthy", await ready.Content.ReadAsStringAsync(Token));
    }

    [Fact]
    public async Task Put_ThenGet_RoundTripsThroughPostgreSql()
    {
        var visitor = VisitorPreferenceApi.CreateVisitorId();
        var before = TimeProvider.System.GetUtcNow();

        using var put = await PutAsync(visitor, "omni.appearance", "{\"theme\":\"givre\",\"density\":2}", Written);
        using var get = Message(HttpMethod.Get, $"{VisitorPreferenceApi.Route}/omni.appearance", visitor);
        using var one = await Client.SendAsync(get, Token);
        using var list = Message(HttpMethod.Get, $"{VisitorPreferenceApi.Route}?since={Uri.EscapeDataString(Written.AddSeconds(-1).ToString("O"))}", visitor);
        using var changed = await Client.SendAsync(list, Token);

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var stored = await put.Content.ReadFromJsonAsync<VisitorPreferenceDto>(Token);
        // The browser's date is kept for arbitration; the receipt date is the server's, at the write.
        Assert.Equal(new VisitorPreferenceDto("omni.appearance", "{\"theme\":\"givre\",\"density\":2}", Written), stored! with { ReceivedAt = null });
        Assert.InRange(stored.ReceivedAt!.Value, before.AddTicks(-(before.Ticks % TimeSpan.TicksPerMicrosecond)), TimeProvider.System.GetUtcNow());
        Assert.Equal(stored, await one.Content.ReadFromJsonAsync<VisitorPreferenceDto>(Token));
        Assert.Equal([stored], (await changed.Content.ReadFromJsonAsync<VisitorPreferenceDto[]>(Token))!);
    }

    [Fact]
    public async Task Put_OfAFutureDate_AnswersTheServerDateItStored()
    {
        var visitor = VisitorPreferenceApi.CreateVisitorId();
        var before = TimeProvider.System.GetUtcNow();

        using var put = await PutAsync(visitor, "omni.appearance", "1", before.AddDays(1));
        var acknowledged = await put.Content.ReadFromJsonAsync<VisitorPreferenceDto>(Token);
        using var get = Message(HttpMethod.Get, $"{VisitorPreferenceApi.Route}/omni.appearance", visitor);
        using var one = await Client.SendAsync(get, Token);

        // The server is the authority for dates: the browser learns the date the server kept, not its own clock's.
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.NotNull(acknowledged);
        Assert.Equal("1", acknowledged.Value);
        Assert.InRange(acknowledged.UpdatedAt, before, TimeProvider.System.GetUtcNow());
        Assert.Equal(acknowledged, await one.Content.ReadFromJsonAsync<VisitorPreferenceDto>(Token));
    }

    [Fact]
    public async Task Put_OlderThanTheStoredValue_AnswersTheValueTheServerKept()
    {
        var visitor = VisitorPreferenceApi.CreateVisitorId();
        using var first = await PutAsync(visitor, "omni.appearance", "2", Written);
        var kept = await first.Content.ReadFromJsonAsync<VisitorPreferenceDto>(Token);

        using var older = await PutAsync(visitor, "omni.appearance", "1", Written.AddMinutes(-1));

        // The refused write answers the kept row, with its own receipt date: nothing was received.
        Assert.Equal(HttpStatusCode.OK, older.StatusCode);
        Assert.NotNull(kept?.ReceivedAt);
        Assert.Equal(new VisitorPreferenceDto("omni.appearance", "2", Written, kept.ReceivedAt), await older.Content.ReadFromJsonAsync<VisitorPreferenceDto>(Token));
    }

    [Fact]
    public async Task Get_OfAKeyNeverStored_Is204_AndAnotherVisitorSeesNothing()
    {
        var owner = VisitorPreferenceApi.CreateVisitorId();
        using var put = await PutAsync(owner, "omni.appearance", "1", Written);

        using var missing = Message(HttpMethod.Get, $"{VisitorPreferenceApi.Route}/omni.grid.orders", owner);
        using var other = Message(HttpMethod.Get, $"{VisitorPreferenceApi.Route}/omni.appearance", VisitorPreferenceApi.CreateVisitorId());
        using var otherList = Message(HttpMethod.Get, VisitorPreferenceApi.Route, VisitorPreferenceApi.CreateVisitorId());

        Assert.Equal(HttpStatusCode.NoContent, (await Client.SendAsync(missing, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Client.SendAsync(other, Token)).StatusCode);
        Assert.Empty((await (await Client.SendAsync(otherList, Token)).Content.ReadFromJsonAsync<VisitorPreferenceDto[]>(Token))!);
    }

    [Fact]
    public async Task Requests_WithoutAValidVisitorHeader_AreRefusedAsProblems()
    {
        using var noHeader = Message(HttpMethod.Get, VisitorPreferenceApi.Route, visitor: null);
        using var forged = Message(HttpMethod.Get, VisitorPreferenceApi.Route, "' OR 1=1 --");

        var first = await ProblemAsync(await Client.SendAsync(noHeader, Token), HttpStatusCode.BadRequest);
        await ProblemAsync(await Client.SendAsync(forged, Token), HttpStatusCode.BadRequest);

        Assert.Contains(VisitorPreferenceApi.VisitorHeader, first.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Put_OfAValueThatIsNotJson_OrOfAMalformedBody_IsABadRequest()
    {
        var visitor = VisitorPreferenceApi.CreateVisitorId();
        using var notJson = await PutAsync(visitor, "omni.appearance", "<script>alert(1)</script>", Written);
        using var malformed = Message(HttpMethod.Put, $"{VisitorPreferenceApi.Route}/omni.appearance", visitor);
        malformed.Content = new StringContent("{\"value\":", Encoding.UTF8, "application/json");

        await ProblemAsync(notJson, HttpStatusCode.BadRequest);
        await ProblemAsync(await Client.SendAsync(malformed, Token), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Put_OfAValueOverTheLimit_IsABadRequest_AndStoresNothing()
    {
        var visitor = VisitorPreferenceApi.CreateVisitorId();
        var tooLong = "\"" + new string('a', 16_384) + "\"";

        await ProblemAsync(await PutAsync(visitor, "omni.appearance", tooLong, Written), HttpStatusCode.BadRequest);

        using var get = Message(HttpMethod.Get, $"{VisitorPreferenceApi.Route}/omni.appearance", visitor);
        Assert.Equal(HttpStatusCode.NoContent, (await Client.SendAsync(get, Token)).StatusCode);
    }

    [Fact]
    public async Task Put_OfABodyOverTheRequestSizeLimit_IsPayloadTooLarge_AndStoresNothing()
    {
        var visitor = VisitorPreferenceApi.CreateVisitorId();
        // Past the 128 KiB the endpoint reads at most: refused while it is read, before the value is validated.
        var tooLarge = "\"" + new string('a', (int)VisitorPreferencesController.MaxRequestBodyBytes) + "\"";

        await ProblemAsync(await PutAsync(visitor, "omni.appearance", tooLarge, Written), HttpStatusCode.RequestEntityTooLarge);

        using var get = Message(HttpMethod.Get, $"{VisitorPreferenceApi.Route}/omni.appearance", visitor);
        Assert.Equal(HttpStatusCode.NoContent, (await Client.SendAsync(get, Token)).StatusCode);
    }

    [Fact]
    public async Task Cors_AnswersThePreflightOfTheFrontOrigin_Only()
    {
        using var front = Preflight(ShowcaseApiFactory.FrontOrigin);
        using var other = Preflight("https://attacker.example");

        using var allowed = await Client.SendAsync(front, Token);
        using var refused = await Client.SendAsync(other, Token);

        Assert.Equal(ShowcaseApiFactory.FrontOrigin, Assert.Single(allowed.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains(VisitorPreferenceApi.VisitorHeader, allowed.Headers.GetValues("Access-Control-Allow-Headers").Single(), StringComparison.OrdinalIgnoreCase);
        Assert.False(refused.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(allowed.Headers.Contains("Access-Control-Allow-Credentials"));

        static HttpRequestMessage Preflight(string origin)
        {
            var message = new HttpRequestMessage(HttpMethod.Options, $"{VisitorPreferenceApi.Route}/omni.appearance");
            message.Headers.Add("Origin", origin);
            message.Headers.Add("Access-Control-Request-Method", "PUT");
            message.Headers.Add("Access-Control-Request-Headers", $"content-type,{VisitorPreferenceApi.VisitorHeader.ToLowerInvariant()}");
            return message;
        }
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, true)]
    [InlineData(HttpStatusCode.BadRequest, false)]
    public async Task Responses_CarryTheSecurityHeaders(HttpStatusCode status, bool withVisitor)
    {
        // A refusal is converted from an exception after the response was cleared: its headers too.
        using var get = Message(HttpMethod.Get, VisitorPreferenceApi.Route, withVisitor ? VisitorPreferenceApi.CreateVisitorId() : null);
        using var response = await Client.SendAsync(get, Token);

        Assert.Equal(status, response.StatusCode);
        SecurityHeaderAssert.Carried(response);
    }

    [Fact]
    public async Task AnUnexpectedFailure_Is500_WithTheSecurityHeaders()
    {
        await using var failing = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddScoped<IVisitorPreferenceService, FailingPreferenceService>()));
        using var client = failing.CreateClient();
        using var get = Message(HttpMethod.Get, VisitorPreferenceApi.Route, VisitorPreferenceApi.CreateVisitorId());
        using var response = await client.SendAsync(get, Token);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        SecurityHeaderAssert.Carried(response);
    }

    [Fact]
    public async Task AnUnknownRoute_IsAProblemToo()
    {
        using var response = await Client.GetAsync("/api/unknown", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }
}
