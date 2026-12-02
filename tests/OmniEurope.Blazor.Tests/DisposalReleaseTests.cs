using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// A disposal whose <c>detach</c> meets a JavaScript runtime already disposed (the page is ending under the component):
/// nothing escapes the component's <c>DisposeAsync</c>, and every module it imported is still released. Covers the shared
/// <c>OmniScriptModule.DetachAndReleaseAsync</c> (through <see cref="OmniMap"/>), <see cref="OmniBackToTop"/> and the
/// <c>SelectOnFocus</c> script of the text fields.
/// </summary>
public sealed class DisposalReleaseTests : OmniBunitContext
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private ManualJSRuntime InstallRuntimeWhoseDetachFindsItDisposed()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.CallFailures["detach"] = new ObjectDisposedException("JSRuntime");
        Services.AddSingleton<IJSRuntime>(runtime);
        return runtime;
    }

    private static async Task AssertDetachedThenReleasedAsync(ManualJSRuntime runtime, int releases, Func<Task> dispose)
    {
        await dispose();

        await runtime.Module.Disposal.Task.WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken);
        Assert.Contains("detach", runtime.Module.Calls);
        // Every import hands out the same recording module: the map releases its own script and its tooltip script.
        Assert.Equal(releases, runtime.Module.Disposals);
    }

    [Fact]
    public async Task Map_WhoseDetachFindsTheRuntimeDisposed_DisposesWithoutThrowing_AndReleasesItsModule()
    {
        var runtime = InstallRuntimeWhoseDetachFindsItDisposed();
        var map = Render<OmniMap>();
        map.WaitForAssertion(() => Assert.Contains("attach", runtime.Module.Calls), Patience);

        await AssertDetachedThenReleasedAsync(runtime, 2, () => map.InvokeAsync(() => map.Instance.DisposeAsync().AsTask()));
    }

    [Fact]
    public async Task BackToTop_WhoseDetachFindsTheRuntimeDisposed_DisposesWithoutThrowing_AndReleasesItsModule()
    {
        var runtime = InstallRuntimeWhoseDetachFindsItDisposed();
        var button = Render<OmniBackToTop>();
        button.WaitForAssertion(() => Assert.Contains("attach", runtime.Module.Calls), Patience);

        await AssertDetachedThenReleasedAsync(runtime, 1, () => button.InvokeAsync(() => button.Instance.DisposeAsync().AsTask()));
    }

    [Fact]
    public async Task SelectOnFocus_WhoseDetachFindsTheRuntimeDisposed_DisposesWithoutThrowing_AndReleasesItsModule()
    {
        var runtime = InstallRuntimeWhoseDetachFindsItDisposed();
        var text = "Camille";
        var box = Render<OmniTextBox>(parameters => parameters
            .Add(c => c.SelectOnFocus, true).Add(c => c.Value, text).Add(c => c.ValueExpression, () => text));
        box.WaitForAssertion(() => Assert.Contains("attach", runtime.Module.Calls), Patience);

        await AssertDetachedThenReleasedAsync(runtime, 1, () => box.InvokeAsync(() => box.Instance.DisposeAsync().AsTask()));
    }
}
