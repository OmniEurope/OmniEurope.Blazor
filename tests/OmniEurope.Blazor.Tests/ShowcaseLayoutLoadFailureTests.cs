using Bunit;
using Microsoft.Extensions.DependencyInjection;
using OmniEurope.Blazor.Showcase.Theming;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// A look that cannot be read must not keep the boot splash forever: the layout shows the page in the shipped look,
/// and the theme state forgets the failed read so a later load reads again.
/// </summary>
public sealed class ShowcaseLayoutLoadFailureTests : OmniBunitContext
{
    private readonly FailingStylesheetResponder _stylesheet = new();

    public ShowcaseLayoutLoadFailureTests()
    {
        Services.AddShowcaseShell(":root { --omni-color-accent: #2563eb; }");
        Services.AddScoped(_ => new HttpClient(_stylesheet) { BaseAddress = new Uri("https://localhost/") });
    }

    [Fact]
    public async Task Layout_LeavesTheSplash_AndALaterLoadReadsAgain_WhenTheStylesheetCannotBeRead()
    {
        var layout = this.RenderShowcaseLayout();

        layout.WaitForAssertion(() => Assert.NotNull(layout.Find("#page")));
        var reads = _stylesheet.Requests;
        Assert.True(reads >= 1);

        await Assert.ThrowsAsync<HttpRequestException>(() => Services.GetRequiredService<ThemeState>().LoadAsync(Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(reads + 1, _stylesheet.Requests);
    }

    /// <summary>A stylesheet host that is unreachable: every request fails, and is counted.</summary>
    private sealed class FailingStylesheetResponder : HttpMessageHandler
    {
        private int _requests;

        public int Requests => Volatile.Read(ref _requests);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requests);
            return Task.FromException<HttpResponseMessage>(new HttpRequestException("The stylesheet host is unreachable."));
        }
    }
}
