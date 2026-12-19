using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// The update module of an application: a newer deployment reloads the tab on its own only when nothing is unsaved
/// (no field typed into, nothing the host holds), tries again on every safe moment the script reports (navigations
/// included, which forget only the fields out of the page, and the host's MarkSavedAsync, which clears them all), one
/// attempt at a time, through the script's single check-and-reload call; input is
/// tracked from the first render, so an AutoReload turned on later arms then; the first
/// load of a new version, with release notes registered, shows the success alert and the "what's new" window with the
/// unseen entries, and nothing on a first visit or on a later load of the same version (the script's memory of the
/// version last run, proved in <c>tests/js/new-version.test.mjs</c>); the version of the app menu opens every entry.
/// </summary>
public sealed class AppUpdateTests : OmniBunitContext
{
    private const string Current = "2.4.0+abc";

    private const string Notes = """
        { "entries": [
            { "version": "2.4.0", "date": "2026-12-19", "title": "Exports plus rapides", "changes": [ "L'export Excel prend deux fois moins de temps." ] },
            { "version": "2.3.0", "date": "2026-12-02", "changes": [ "Les dates suivent la langue choisie." ] },
            { "version": "2.2.0", "changes": [ "Premier historique." ] }
        ] }
        """;

    [Fact]
    public async Task ANewerVersion_ReloadsAtOnce_WhenNothingIsUnsaved()
    {
        var module = Module(unsaved: false);
        var component = RenderBanner(autoReload: true);

        await ReportAsync(component, module, "2.5.0");

        Assert.Single(module.Invocations["trackInput"]);
        Assert.Single(module.Invocations["armAutoReload"]);
        Assert.Single(module.Invocations["reloadIfClean"]);
        Assert.Empty(module.Invocations["reload"]);
        Assert.True(Leaving(component));
    }

    [Fact]
    public async Task UnsavedInput_HoldsTheReload_UntilASafeMomentFindsNothingUnsaved()
    {
        var module = Module(unsaved: true);
        var component = RenderBanner(autoReload: true);

        await ReportAsync(component, module, "2.5.0");
        Assert.False(Leaving(component));

        await component.InvokeAsync(() => BridgeOf(module).Value.OnSafeMoment());
        Assert.False(Leaving(component));

        SetUnsaved(module, false);
        await component.InvokeAsync(() => BridgeOf(module).Value.OnSafeMoment());
        Assert.True(Leaving(component));
        Assert.Equal(3, module.Invocations["reloadIfClean"].Count);

        // Once the page is leaving, a later safe moment asks nothing more.
        await component.InvokeAsync(() => BridgeOf(module).Value.OnSafeMoment());
        Assert.Equal(3, module.Invocations["reloadIfClean"].Count);
    }

    [Fact]
    public async Task TwoSafeMomentsAtOnce_AskTheScriptOnce()
    {
        var module = Module(unsaved: false);
        var pending = module.Setup<bool>("reloadIfClean", _ => true);
        var component = RenderBanner(autoReload: true);
        var bridge = BridgeOf(module).Value;

        var report = component.InvokeAsync(() => bridge.OnNewVersion("2.5.0"));
        var poll = component.InvokeAsync(() => bridge.OnSafeMoment());
        var focusOut = component.InvokeAsync(() => bridge.OnSafeMoment());
        Assert.Single(module.Invocations["reloadIfClean"]);

        pending.SetResult(true);
        await Task.WhenAll(report, poll, focusOut);
        Assert.Single(module.Invocations["reloadIfClean"]);
        Assert.True(Leaving(component));
    }

    [Fact]
    public async Task TheHostsHold_IsToldToTheScript_HoldsTheReload_AndItsReleaseReloads()
    {
        var module = Module(unsaved: false);
        var component = RenderBanner(autoReload: true, hold: true);

        await ReportAsync(component, module, "2.5.0");
        await component.InvokeAsync(() => BridgeOf(module).Value.OnSafeMoment());
        Assert.Empty(module.Invocations["reloadIfClean"]);
        var held = Assert.Single(module.Invocations["holdReload"]);
        Assert.Equal(module.Invocations["watch"][0].Arguments[0], held.Arguments[0]);
        Assert.Equal(true, held.Arguments[1]);

        component.Render(parameters => parameters.Add(banner => banner.HoldReload, false));

        Assert.Equal(false, module.Invocations["holdReload"][^1].Arguments[1]);
        Assert.Single(module.Invocations["reloadIfClean"]);
        Assert.True(Leaving(component));
    }

    [Fact]
    public async Task ANavigation_ForgetsOnlyTheFieldsOutOfThePage_ThenTries()
    {
        var module = Module(unsaved: true);
        var component = RenderBanner(autoReload: true);
        await ReportAsync(component, module, "2.5.0");
        Assert.False(Leaving(component));

        // A navigation asks the script to forget the fields out of the page only, then tries: a field of the layout, or
        // of a page that keeps its form through the change of address, is still unsaved, and the script alone knows
        // which fields left the page.
        Services.GetRequiredService<NavigationManager>().NavigateTo("/autre-page?page=2");
        component.WaitForAssertion(() => Assert.Equal(2, module.Invocations["reloadIfClean"].Count));
        Assert.Single(module.Invocations["forgetDetached"]);
        Assert.Empty(module.Invocations["clearUnsaved"]);
        Assert.False(Leaving(component));

        // The script finds nothing unsaved only once the fields that left are forgotten: the attempt comes after.
        CleanOnceCalled(module, "forgetDetached", times: 2);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/autre-page?page=3");
        component.WaitForAssertion(() => Assert.True(Leaving(component)));
        Assert.Equal(2, module.Invocations["forgetDetached"].Count);
    }

    [Fact]
    public async Task TheHostMarkingItsWorkSaved_ClearsTheTypedFields_AndTriesAtOnce()
    {
        var module = Module(unsaved: true);
        var component = RenderBanner(autoReload: true);
        await ReportAsync(component, module, "2.5.0");
        Assert.False(Leaving(component));

        // A wizard finished and saved: its step fields are out of the page, only the host knows they are saved.
        // The script finds nothing unsaved only once the fields are cleared: the attempt comes after.
        CleanOnceCalled(module, "clearUnsaved", times: 1);
        await component.InvokeAsync(() => component.Instance.MarkSavedAsync());

        Assert.Single(module.Invocations["clearUnsaved"]);
        Assert.Equal(2, module.Invocations["reloadIfClean"].Count);
        Assert.True(Leaving(component));
    }

    [Fact]
    public async Task MarkingSaved_WithoutAutoReload_ClearsTheFields_AndReloadsNothing()
    {
        var module = Module(unsaved: false);
        var component = RenderBanner(autoReload: false);
        await ReportAsync(component, module, "2.5.0");

        await component.InvokeAsync(() => component.Instance.MarkSavedAsync());

        Assert.Single(module.Invocations["clearUnsaved"]);
        Assert.Empty(module.Invocations["reloadIfClean"]);
        Assert.False(Leaving(component));
    }

    [Fact]
    public async Task AutoReloadTurnedOnLater_FindsTheInputTypedBefore_AndArmsThen()
    {
        var module = Module(unsaved: true);
        var component = RenderBanner(autoReload: false);

        // Input is tracked from the first render, so what the reader types before the host turns AutoReload on counts.
        Assert.Single(module.Invocations["trackInput"]);
        await ReportAsync(component, module, "2.5.0");
        Assert.Empty(module.Invocations["armAutoReload"]);
        Assert.Empty(module.Invocations["reloadIfClean"]);

        component.Render(parameters => parameters.Add(banner => banner.AutoReload, true));

        Assert.Single(module.Invocations["armAutoReload"]);
        Assert.Single(module.Invocations["reloadIfClean"]);
        Assert.False(Leaving(component));
        Assert.Single(module.Invocations["trackInput"]);

        // A second render with AutoReload still on arms nothing more.
        component.Render(parameters => parameters.Add(banner => banner.Title, "Mise à jour"));
        Assert.Single(module.Invocations["armAutoReload"]);
    }

    [Fact]
    public async Task WithoutAutoReload_InputIsTracked_ButOnlyTheButtonReloads()
    {
        var module = Module(unsaved: false);
        var component = RenderBanner(autoReload: false);

        await ReportAsync(component, module, "2.5.0");
        await component.InvokeAsync(() => BridgeOf(module).Value.OnSafeMoment());

        Assert.Single(module.Invocations["trackInput"]);
        Assert.Empty(module.Invocations["reloadIfClean"]);
        Assert.False(Leaving(component));

        await component.Find("button.omni-new-version__reload").ClickAsync(new());
        Assert.Single(module.Invocations["reload"]);
        Assert.True(Leaving(component));
    }

    [Fact]
    public void TheFirstLoadOfANewVersion_ShowsTheAlertAndWhatsNew_WithTheUnseenEntries()
    {
        Services.AddOmniEuropeReleaseNotes();
        var module = Module(unsaved: false, previous: "2.2.0+old");

        var component = RenderBanner();

        component.WaitForAssertion(() => Assert.Equal(Current, component.Instance.UpdatedTo));
        var alert = component.Find(".omni-new-version--updated");
        Assert.Contains("omni-alert--success", alert.ClassList);
        Assert.Equal("Mise à jour : version " + Current, alert.QuerySelector(".omni-alert__title")!.TextContent);
        var dialog = component.Find(".omni-whats-new");
        Assert.Equal("Quoi de neuf", dialog.QuerySelector(".omni-dialog__title")!.TextContent.Trim());
        Assert.Equal(
            ["2.4.0 : Exports plus rapides", "2.3.0"],
            dialog.QuerySelectorAll(".omni-release-notes__entry .omni-timeline__title").Select(title => title.TextContent.Trim()));
        Assert.Equal(Current, Assert.Single(module.Invocations["rememberVersion"]).Arguments[0]);
        Assert.Equal("release-notes.json", Assert.Single(module.Invocations["readText"]).Arguments[0]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("2.4.0+other-build")]
    public void AFirstVisit_OrALaterLoadOfTheSameVersion_ShowsNothing(string? previous)
    {
        Services.AddOmniEuropeReleaseNotes();
        var module = Module(unsaved: false, previous: previous);

        var component = RenderBanner();

        Assert.Single(module.Invocations["rememberVersion"]);
        Assert.Null(component.Instance.UpdatedTo);
        Assert.Empty(component.FindAll(".omni-new-version--updated"));
        Assert.Empty(component.FindAll(".omni-whats-new"));
        Assert.Empty(module.Invocations["readText"]);
    }

    [Fact]
    public void WithoutReleaseNotesRegistered_TheVersionIsNotRemembered()
    {
        var module = Module(unsaved: false, previous: "1.0.0");

        RenderBanner();

        Assert.Empty(module.Invocations["rememberVersion"]);
    }

    [Fact]
    public void TheWhatsNewWindow_ClosesAndOpensAgainFromTheAlert_AndTheAlertCanBeDismissed()
    {
        Services.AddOmniEuropeReleaseNotes();
        Module(unsaved: false, previous: "2.3.0");
        var component = RenderBanner();
        component.WaitForAssertion(() => Assert.NotEmpty(component.FindAll(".omni-whats-new__close")));

        component.Find(".omni-whats-new button.omni-dialog__close").Click();
        component.WaitForAssertion(() => Assert.Empty(component.FindAll(".omni-whats-new__close")));
        component.Find("button.omni-new-version__whats-new").Click();
        component.WaitForAssertion(() => Assert.NotEmpty(component.FindAll(".omni-whats-new__close")));
        component.Find("button.omni-whats-new__close").Click();
        component.WaitForAssertion(() => Assert.Empty(component.FindAll(".omni-whats-new__close")));
        component.Find("button.omni-new-version__whats-new").Click();
        component.WaitForAssertion(() => Assert.Single(component.FindAll(".omni-release-notes__entry")));

        component.Find(".omni-new-version--updated .omni-alert__dismiss").Click();
        Assert.Empty(component.FindAll(".omni-new-version--updated"));
    }

    [Fact]
    public void ReleaseNotesOutOfFormat_GiveAnEmptyWindowNotAFailure()
    {
        Services.AddOmniEuropeReleaseNotes(options => options.Url = "notes/app.json");
        var module = Module(unsaved: false, previous: "2.3.0", notes: "{ \"entries\": 3 }");

        var component = RenderBanner();

        component.WaitForAssertion(() => Assert.Equal(Current, component.Instance.UpdatedTo));
        Assert.Empty(component.FindAll(".omni-whats-new"));
        Assert.Empty(component.FindAll("button.omni-new-version__whats-new"));
        Assert.Equal("notes/app.json", Assert.Single(module.Invocations["readText"]).Arguments[0]);
    }

    [Fact]
    public void TheMenuVersion_IsPlainText_WithoutReleaseNotes()
    {
        var menu = Render<OmniAppMenu>(parameters => parameters.Add(m => m.Version, "v2.4.0").Add(m => m.Open, true));

        Assert.Equal("SPAN", menu.Find(".omni-app-menu__version").TagName);
        Assert.Empty(menu.FindAll(".omni-release-notes-dialog"));
    }

    [Fact]
    public void TheMenuVersion_OpensTheReleaseNotesDialog_ListingEveryEntry()
    {
        Services.AddOmniEuropeReleaseNotes();
        Module(unsaved: false);
        var menu = Render<OmniAppMenu>(parameters => parameters
            .Add(m => m.Version, "v2.4.0")
            .Add(m => m.DeployedAt, new DateTimeOffset(2026, 12, 19, 10, 42, 0, TimeSpan.Zero))
            .Add(m => m.TimeZone, TimeZoneInfo.Utc));

        menu.Find("button.omni-app-menu__trigger").Click();
        var version = menu.Find("button.omni-app-menu__release-notes");
        Assert.Equal("dialog", version.GetAttribute("aria-haspopup"));
        Assert.Equal("v2.4.0", version.TextContent.Trim());
        Assert.Contains("19/12/2026", menu.Find(".omni-app-menu__footer").InnerHtml, StringComparison.Ordinal);
        version.Click();

        menu.WaitForAssertion(() => Assert.Equal(3, menu.FindAll(".omni-release-notes-dialog .omni-release-notes__entry").Count));
        var dialog = menu.Find(".omni-release-notes-dialog");
        Assert.Equal("Historique des versions", dialog.QuerySelector(".omni-dialog__title")!.TextContent.Trim());
        Assert.Equal(
            ["2.4.0 : Exports plus rapides", "2.3.0", "2.2.0"],
            dialog.QuerySelectorAll(".omni-timeline__title").Select(title => title.TextContent.Trim()));
        Assert.Contains("L'export Excel prend deux fois moins de temps.", dialog.TextContent, StringComparison.Ordinal);

        menu.Find("button.omni-release-notes-dialog__close").Click();
        menu.WaitForAssertion(() => Assert.Empty(menu.FindAll(".omni-release-notes-dialog .omni-release-notes__entry")));

        // The cross of the dialog closes it too.
        menu.Find("button.omni-app-menu__trigger").Click();
        menu.Find("button.omni-app-menu__release-notes").Click();
        menu.WaitForAssertion(() => Assert.NotEmpty(menu.FindAll(".omni-release-notes-dialog .omni-release-notes__entry")));
        menu.Find(".omni-release-notes-dialog button.omni-dialog__close").Click();
        menu.WaitForAssertion(() => Assert.Empty(menu.FindAll(".omni-release-notes-dialog .omni-release-notes__entry")));
    }

    private BunitJSModuleInterop Module(bool unsaved, string? previous = null, string notes = Notes)
    {
        var module = JSInterop.SetupModule(OmniModules.NewVersion);
        module.SetupVoid("watch", _ => true).SetVoidResult();
        module.SetupVoid("trackInput", _ => true).SetVoidResult();
        module.SetupVoid("armAutoReload", _ => true).SetVoidResult();
        module.SetupVoid("reload", _ => true).SetVoidResult();
        module.SetupVoid("holdReload", _ => true).SetVoidResult();
        module.SetupVoid("forgetDetached", _ => true).SetVoidResult();
        module.SetupVoid("clearUnsaved", _ => true).SetVoidResult();
        module.Setup<string?>("rememberVersion", _ => true).SetResult(previous);
        module.Setup<string?>("readText", _ => true).SetResult(notes);
        SetUnsaved(module, unsaved);
        return module;
    }

    // The latest setup answers: the reader saved, or typed again, between two safe moments. The script leaves only when
    // nothing is unsaved, and says so.
    private static void SetUnsaved(BunitJSModuleInterop module, bool unsaved) =>
        module.Setup<bool>("reloadIfClean", _ => true).SetResult(!unsaved);

    private IRenderedComponent<OmniNewVersionBanner> RenderBanner(bool autoReload = false, bool hold = false) =>
        Render<OmniNewVersionBanner>(parameters => parameters
            .Add(banner => banner.CurrentVersion, Current)
            .Add(banner => banner.VersionUrl, "appsettings.json")
            .Add(banner => banner.AutoReload, autoReload)
            .Add(banner => banner.HoldReload, hold));

    // The script answers "leaving" only once the method that forgets the fields has run that many times; before, the
    // earlier answer (something unsaved) still holds. So a leave proves the forgetting came first.
    private static void CleanOnceCalled(BunitJSModuleInterop module, string identifier, int times) =>
        module.Setup<bool>("reloadIfClean", _ => module.Invocations[identifier].Count >= times).SetResult(true);

    // The page is leaving: the button shows it is busy until the page goes, as after a click.
    private static bool Leaving(IRenderedComponent<OmniNewVersionBanner> component) =>
        component.Find("button.omni-new-version__reload").GetAttribute("aria-busy") == "true";

    private static DotNetObjectReference<NewVersionInteropBridge> BridgeOf(BunitJSModuleInterop module) =>
        (DotNetObjectReference<NewVersionInteropBridge>)module.Invocations["watch"][0].Arguments[1]!;

    // What the script does once a read gives another version: it calls the bridge, outside the renderer.
    private static Task ReportAsync(IRenderedComponent<OmniNewVersionBanner> component, BunitJSModuleInterop module, string version) =>
        component.InvokeAsync(() => BridgeOf(module).Value.OnNewVersion(version));
}