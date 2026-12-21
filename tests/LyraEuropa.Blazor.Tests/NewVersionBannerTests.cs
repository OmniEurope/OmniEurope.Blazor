using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The new version banner: the watch of the version endpoint starts on the first interactive render (its first read
/// is immediate, which <c>tests/js/new-version.test.mjs</c> proves on the script), the banner and its button appear in
/// the very render that follows the script's report, the button asks the script to reload, and prerendering, a lost
/// circuit and the disposal fail nothing.
/// </summary>
public sealed class NewVersionBannerTests : LyraBunitContext
{
    private const string Current = "1.4.0+abc";

    [Fact]
    public void TheFirstRender_StartsTheWatch_WithEverySetting_AndDrawsNothingYet()
    {
        var module = WatchingModule();

        var component = RenderBanner(parameters => parameters
            .Add(banner => banner.VersionProperty, "App.Version")
            .Add(banner => banner.CheckInterval, TimeSpan.FromSeconds(30)));

        var watch = Assert.Single(module.Invocations["watch"]);
        Assert.False(string.IsNullOrWhiteSpace(watch.Arguments[0] as string));
        Assert.NotNull(watch.Arguments[1]);
        Assert.Equal("appsettings.json", watch.Arguments[2]);
        Assert.Equal("App.Version", watch.Arguments[3]);
        Assert.Equal(Current, watch.Arguments[4]);
        Assert.Equal(30000, watch.Arguments[5]);
        Assert.Empty(component.FindAll(".lyra-new-version"));
        Assert.Null(component.Instance.DeployedVersion);
    }

    [Fact]
    public void TheDefaults_AreTheVersionProperty_AndOneMinute()
    {
        var module = WatchingModule();

        RenderBanner();

        var watch = Assert.Single(module.Invocations["watch"]);
        Assert.Equal("version", watch.Arguments[3]);
        Assert.Equal(60000, watch.Arguments[5]);
    }

    [Fact]
    public async Task TheScriptsReport_ShowsTheBannerAndItsButton_InTheRenderThatFollows_AndRaisesTheCallbackOnce()
    {
        var module = WatchingModule();
        var reported = new List<string>();
        var component = RenderBanner(parameters => parameters
            .Add(banner => banner.OnNewVersion, version => reported.Add(version)));

        await ReportAsync(component, module, "1.5.0+def");

        var alert = component.Find(".lyra-alert.lyra-new-version");
        Assert.Equal("alert", alert.GetAttribute("role"));
        Assert.Contains("lyra-alert--info", alert.ClassList);
        Assert.Contains("lyra-alert--tonal", alert.ClassList);
        Assert.Equal("Une nouvelle version est disponible", alert.QuerySelector(".lyra-alert__title")!.TextContent);
        Assert.Equal("Rechargez la page pour l'utiliser.", alert.QuerySelector(".lyra-new-version__message")!.TextContent);
        var button = alert.QuerySelector("button.lyra-new-version__reload")!;
        Assert.Equal("Recharger", button.TextContent.Trim());
        Assert.Null(button.GetAttribute("aria-busy"));
        Assert.Equal("1.5.0+def", component.Instance.DeployedVersion);
        Assert.Equal(["1.5.0+def"], reported);

        // A second report, from an overlapping read, changes nothing.
        await ReportAsync(component, module, "1.6.0");
        Assert.Equal("1.5.0+def", component.Instance.DeployedVersion);
        Assert.Single(reported);
    }

    [Fact]
    public async Task TheButton_AsksTheScriptToReload_AndStaysBusyUntilThePageGoes()
    {
        var module = WatchingModule();
        module.SetupVoid("reload", _ => true).SetVoidResult();
        var component = RenderBanner();
        await ReportAsync(component, module, "2.0.0");

        await component.Find("button.lyra-new-version__reload").ClickAsync(new());

        Assert.Single(module.Invocations["reload"]);
        Assert.Equal("true", component.Find("button.lyra-new-version__reload").GetAttribute("aria-busy"));
    }

    [Fact]
    public async Task TheButton_PassesTheDeployedVersionToTheScript_ForTheReloadEvent()
    {
        var module = WatchingModule();
        module.SetupVoid("reload", _ => true).SetVoidResult();
        var component = RenderBanner();
        await ReportAsync(component, module, "2.0.0");

        await component.Find("button.lyra-new-version__reload").ClickAsync(new());

        Assert.Equal("2.0.0", Assert.Single(module.Invocations["reload"]).Arguments[0]);
    }

    [Fact]
    public async Task OnReload_IsRaisedOnceWithTheDeployedVersion_BeforeTheScriptReloads()
    {
        var module = WatchingModule();
        module.SetupVoid("reload", _ => true).SetVoidResult();
        var raised = new List<(string Version, int ScriptReloads)>();
        var component = RenderBanner(parameters => parameters.Add(
            banner => banner.OnReload,
            EventCallback.Factory.Create<string>(this, version => raised.Add((version, module.Invocations["reload"].Count)))));
        await ReportAsync(component, module, "2.0.0");
        Assert.Empty(raised);

        await component.Find("button.lyra-new-version__reload").ClickAsync(new());

        Assert.Equal([("2.0.0", 0)], raised);
        Assert.Single(module.Invocations["reload"]);
    }

    [Fact]
    public async Task OnReload_IsNotRaisedByTheAutomaticReload()
    {
        var module = WatchingModule();
        module.SetupVoid("reload", _ => true).SetVoidResult();
        module.SetupVoid("armAutoReload", _ => true).SetVoidResult();
        module.Setup<bool>("reloadIfClean", _ => true).SetResult(true);
        var raised = 0;
        var component = RenderBanner(parameters => parameters
            .Add(banner => banner.AutoReload, true)
            .Add(banner => banner.OnReload, EventCallback.Factory.Create<string>(this, _ => raised++)));

        await ReportAsync(component, module, "2.0.0");

        Assert.Single(module.Invocations["reloadIfClean"]);
        Assert.Equal(0, raised);
        Assert.Empty(module.Invocations["reload"]);
    }

    [Fact]
    public async Task AFailingOnReload_DoesNotStopTheReload()
    {
        var module = WatchingModule();
        module.SetupVoid("reload", _ => true).SetVoidResult();
        var component = RenderBanner(parameters => parameters.Add(
            banner => banner.OnReload,
            EventCallback.Factory.Create<string>(this, _ => throw new InvalidOperationException("host failed"))));
        await ReportAsync(component, module, "2.0.0");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => component.Find("button.lyra-new-version__reload").ClickAsync(new()));

        Assert.Single(module.Invocations["reload"]);
    }

    [Theory]
    [InlineData("en-US", "A new version is available", "Reload")]
    [InlineData("de-DE", "Eine neue Version ist verfügbar", "Neu laden")]
    [InlineData("pl-PL", "Dostępna jest nowa wersja", "Odśwież")]
    public async Task TheDefaultTexts_FollowTheUiCulture(string cultureName, string title, string reload)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var module = WatchingModule();
            var component = RenderBanner();
            await ReportAsync(component, module, "2.0.0");

            Assert.Equal(title, component.Find(".lyra-alert__title").TextContent);
            Assert.Equal(reload, component.Find("button.lyra-new-version__reload").TextContent.Trim());
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public async Task TheTexts_ReplaceTheDefaults_AndIdClassAndAttributesGoOnTheAlert()
    {
        var module = WatchingModule();
        var component = RenderBanner(parameters => parameters
            .Add(banner => banner.Title, "Mise à jour")
            .Add(banner => banner.Message, "Une version plus récente est en ligne.")
            .Add(banner => banner.ReloadLabel, "Mettre à jour")
            .Add(banner => banner.Id, "new-version")
            .Add(banner => banner.Class, "app-update")
            .AddUnmatched("data-test", "update"));

        await ReportAsync(component, module, "2.0.0");

        var alert = component.Find("#new-version");
        Assert.Contains("app-update", alert.ClassList);
        Assert.Equal("update", alert.GetAttribute("data-test"));
        Assert.Equal("Mise à jour", alert.QuerySelector(".lyra-alert__title")!.TextContent);
        Assert.Equal("Une version plus récente est en ligne.", alert.QuerySelector(".lyra-new-version__message")!.TextContent);
        Assert.Equal("Mettre à jour", alert.QuerySelector("button")!.TextContent.Trim());
    }

    [Theory]
    [InlineData("", "version.json")]
    [InlineData("  ", "version.json")]
    [InlineData("1.0.0", "")]
    [InlineData("1.0.0", " ")]
    public void ABlankVersionOrAddress_IsRefused(string current, string url) =>
        Assert.ThrowsAny<ArgumentException>(() => Render<LyraNewVersionBanner>(parameters => parameters
            .Add(banner => banner.CurrentVersion, current)
            .Add(banner => banner.VersionUrl, url)));

    [Theory]
    [InlineData(999)]
    [InlineData(2_147_483_648)]
    public void AnIntervalOutsideOneSecondAndTheScriptsTimerRange_IsRefused(long milliseconds) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderBanner(parameters => parameters
            .Add(banner => banner.CheckInterval, TimeSpan.FromMilliseconds(milliseconds))));

    [Fact]
    public async Task TheDisposal_StopsTheWatch_AndAReportAfterItShowsNothing()
    {
        var module = WatchingModule();
        module.SetupVoid("stop", _ => true).SetVoidResult();
        var component = RenderBanner();
        // Taken before the disposal, which releases the reference: a report already on its way still arrives.
        var bridge = BridgeOf(module).Value;

        await component.InvokeAsync(() => component.Instance.DisposeAsync().AsTask());
        await component.InvokeAsync(() => bridge.OnNewVersion("2.0.0"));

        var stop = Assert.Single(module.Invocations["stop"]);
        Assert.Equal(module.Invocations["watch"][0].Arguments[0], stop.Arguments[0]);
        Assert.Null(component.Instance.DeployedVersion);
    }

    [Fact]
    public async Task ALostCircuit_FailsNeitherTheWatch_NorTheReload_NorTheDisposal()
    {
        var module = JSInterop.SetupModule(LyraModules.NewVersion);
        var lost = new JSDisconnectedException("circuit perdu");
        module.SetupVoid("watch", _ => true).SetException(lost);
        module.SetupVoid("reload", _ => true).SetException(lost);
        module.SetupVoid("stop", _ => true).SetException(lost);
        var component = RenderBanner();
        await component.InvokeAsync(() => BridgeOf(module).Value.OnNewVersion("2.0.0"));

        await component.Find("button.lyra-new-version__reload").ClickAsync(new());
        await DisposeComponentsAsync();

        Assert.Single(module.Invocations["reload"]);
        Assert.Single(module.Invocations["stop"]);
    }

    [Fact]
    public async Task AModuleThatCannotLoad_DrawsNothing_AndThrowsNothing()
    {
        var runtime = new LostCircuitRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);

        var component = RenderBanner();
        Assert.Empty(component.FindAll(".lyra-new-version"));
        await DisposeComponentsAsync();

        Assert.Equal(["import " + LyraModules.NewVersion], runtime.Calls);
    }

    [Fact]
    public void UnderPrerendering_NothingIsDrawn()
    {
        SetRendererInfo(new RendererInfo("Static", isInteractive: false));

        var component = RenderBanner();

        Assert.Equal(string.Empty, component.Markup.Trim());
    }

    private BunitJSModuleInterop WatchingModule()
    {
        var module = JSInterop.SetupModule(LyraModules.NewVersion);
        module.SetupVoid("watch", _ => true).SetVoidResult();
        return module;
    }

    private IRenderedComponent<LyraNewVersionBanner> RenderBanner(
        Action<ComponentParameterCollectionBuilder<LyraNewVersionBanner>>? configure = null) =>
        Render<LyraNewVersionBanner>(parameters =>
        {
            parameters
                .Add(banner => banner.CurrentVersion, Current)
                .Add(banner => banner.VersionUrl, "appsettings.json");
            configure?.Invoke(parameters);
        });

    private static DotNetObjectReference<NewVersionInteropBridge> BridgeOf(BunitJSModuleInterop module) =>
        (DotNetObjectReference<NewVersionInteropBridge>)module.Invocations["watch"][0].Arguments[1]!;

    // What the script does once a read gives another version: it calls the bridge, outside the renderer.
    private static Task ReportAsync(IRenderedComponent<LyraNewVersionBanner> component, BunitJSModuleInterop module, string version) =>
        component.InvokeAsync(() => BridgeOf(module).Value.OnNewVersion(version));

    /// <summary>A runtime whose circuit is gone: every call, the module import first, throws.</summary>
    private sealed class LostCircuitRuntime : ForwardingJSRuntime
    {
        internal List<string> Calls { get; } = [];

        public override ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Calls.Add(identifier == "import" && args is [string path, ..] ? identifier + " " + path : identifier);
            throw new JSDisconnectedException("circuit perdu");
        }
    }
}
